using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.FeatureModules
{
    internal static class FeatureModuleSettingsStore
    {
        internal const int CurrentSchemaVersion = 12;
        internal const string FileName = "FeatureModules.json";
        // Optional default-OFF presentation key. Not a schema change: earlier
        // releases ignore an unknown key, and a missing key means hidden.
        internal const string ShowOriginalSummonElementalId = "show-original-summon-elemental";
        // Optional default-ON Turn Undead feat offer; also not a schema change.
        internal const string TurnUndeadId = "turn-undead";
        internal const string BlackTentaclesId = "black-tentacles";

        // Strict JSON tokens for the recovery-only pass. In particular a numeric
        // exponent requires digits, and quoted text cannot look like a number token.
        private static readonly Regex RecoveryToken = new Regex(
            @"\G(?:(?<number>-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?)|" +
            @"""(?:[^""\\\x00-\x1F]|\\(?:[""\\/bfnrt]|u[0-9A-Fa-f]{4}))*""|" +
            @"/\*[\s\S]*?\*/|//[^\r\n]*|" +
            @"[{}\[\]:,]|true|false|null|[ \t\r\n]+)", RegexOptions.CultureInvariant);

        internal static FeatureModuleSettingsState Load(string modPath,
            Action<string> warning = null, Func<DateTime> utcNow = null)
        {
            if (string.IsNullOrWhiteSpace(modPath))
                throw new ArgumentException("A mod path is required.", "modPath");
            string path = System.IO.Path.Combine(modPath, FileName);
            if (!File.Exists(path))
                return new FeatureModuleSettingsState(
                    FeatureModuleConfiguration.Defaults, path, "missing-defaults", false);
            try
            {
                JObject root = ReadSettings(File.ReadAllText(path), path);
                int schema = ReadSchema(root["schemaVersion"], path);
                bool gunslinger = ReadDefaultOn(root, FeatureModuleConfiguration.GunslingerId);
                bool acadamae = ReadDefaultOn(root,
                    FeatureModuleConfiguration.AcadamaeGraduateId);
                bool shieldOther = ReadDefaultOn(root,
                    FeatureModuleConfiguration.ShieldOtherId);
                bool expandedSummoning = ReadDefaultOn(root,
                    FeatureModuleConfiguration.ExpandedSummoningId);
                bool elvenBranchedSpears = ReadDefaultOn(root,
                    FeatureModuleConfiguration.ElvenBranchedSpearsId);
                bool easternWeapons = ReadDefaultOn(root,
                    FeatureModuleConfiguration.EasternWeaponsId);
                bool brownFurTransmuter = ReadDefaultOn(root,
                    FeatureModuleConfiguration.BrownFurTransmuterId);
                bool urbanBarbarian = ReadDefaultOn(root,
                    FeatureModuleConfiguration.UrbanBarbarianId);
                bool bodyguardFeats = ReadDefaultOn(root,
                    FeatureModuleConfiguration.BodyguardFeatsId);
                bool protectionFromAlignmentControlImmunity = ReadDefaultOn(root,
                    FeatureModuleConfiguration
                        .ProtectionFromAlignmentControlImmunityId);
                bool elementalRaces = ReadDefaultOn(root,
                    FeatureModuleConfiguration.ElementalRacesId);
                bool teleportationSpells = ReadDefaultOn(root,
                    FeatureModuleConfiguration.TeleportationSpellsId);
                bool magicCircleSpells = ReadDefaultOn(root,
                    FeatureModuleConfiguration.MagicCircleSpellsId);
                bool showOriginalSummonElemental = ReadDefaultOff(root,
                    ShowOriginalSummonElementalId);
                bool turnUndead = ReadDefaultOn(root, TurnUndeadId);
                bool blackTentacles = ReadDefaultOn(root, BlackTentaclesId);
                var state = new FeatureModuleSettingsState(
                    new FeatureModuleConfiguration(gunslinger, acadamae,
                        shieldOther, expandedSummoning, elvenBranchedSpears,
                        easternWeapons, brownFurTransmuter, urbanBarbarian,
                        bodyguardFeats,
                        protectionFromAlignmentControlImmunity,
                        elementalRaces, teleportationSpells, magicCircleSpells), path,
                    schema < CurrentSchemaVersion ? "migrated-schema-" + schema :
                        "settings", false, showOriginalSummonElemental, turnUndead, blackTentacles);
                if (schema < CurrentSchemaVersion)
                    PersistMigration(state, schema, warning);
                return state;
            }
            catch (Exception exception)
            {
                if (exception is UnsupportedFeatureModuleSchemaException) throw;
                DateTime now = (utcNow ?? (() => DateTime.UtcNow))();
                string quarantine = path + ".malformed." +
                    now.ToString("yyyyMMddTHHmmssfffffffZ", CultureInfo.InvariantCulture);
                string evidence;
                try
                {
                    File.Copy(path, quarantine, false);
                    evidence = "quarantined=" + quarantine;
                }
                catch (Exception copyException)
                {
                    evidence = "quarantine-failed=" + copyException.GetType().FullName +
                        ":" + copyException.Message;
                }
                if (warning != null) warning("Malformed feature-module settings at " +
                    path + "; recovered defaults (all modules ON); " + evidence +
                    "; error=" +
                    exception.GetType().FullName + ":" + exception.Message);
                return new FeatureModuleSettingsState(
                    FeatureModuleConfiguration.Defaults, path,
                    "malformed-recovery", true);
            }
        }

        /// <summary>
        /// Persists a successful schema migration as a best-effort step.
        /// A write failure must never change this session's configuration:
        /// the file parsed cleanly, so its own ON/OFF values stand, the
        /// original file is left exactly as it was, and the failure is
        /// reported as a WRITE failure rather than as a malformed file.
        /// Previously this Save ran inside the parse try, so any I/O failure
        /// here was caught by the generic malformed handler, which quarantined
        /// a perfectly valid file, reset every module to ON and told the player
        /// the file was malformed when it was not. Reachable causes include a
        /// read-only settings file, an unwritable Program Files Mods tree, and
        /// a transient antivirus or backup lock; Save uses File.Replace, which
        /// throws UnauthorizedAccessException on a read-only destination.
        /// </summary>
        private static void PersistMigration(FeatureModuleSettingsState state,
            int schema, Action<string> warning)
        {
            try
            {
                Save(state);
            }
            catch (Exception exception)
            {
                state.MarkMigrationWriteFailed();
                if (warning != null) warning(
                    "Could not write the migrated feature-module settings from schema " +
                    schema + " to " + CurrentSchemaVersion + " at " + state.Path +
                    "; the settings file is valid and its own values remain in effect " +
                    "for this session, and the original file was left unchanged; error=" +
                    exception.GetType().FullName + ":" + exception.Message);
            }
        }

        internal static void Save(FeatureModuleSettingsState state)
        {
            if (state == null) throw new ArgumentNullException("state");
            JObject root = new JObject
            {
                ["schemaVersion"] = CurrentSchemaVersion,
                [FeatureModuleConfiguration.GunslingerId] = state.Pending.Gunslinger,
                [FeatureModuleConfiguration.AcadamaeGraduateId] =
                    state.Pending.AcadamaeGraduate,
                [FeatureModuleConfiguration.ShieldOtherId] = state.Pending.ShieldOther,
                [FeatureModuleConfiguration.ExpandedSummoningId] =
                    state.Pending.ExpandedSummoning,
                [FeatureModuleConfiguration.ElvenBranchedSpearsId] =
                    state.Pending.ElvenBranchedSpears,
                [FeatureModuleConfiguration.EasternWeaponsId] =
                    state.Pending.EasternWeapons,
                [FeatureModuleConfiguration.BrownFurTransmuterId] =
                    state.Pending.BrownFurTransmuter,
                [FeatureModuleConfiguration.UrbanBarbarianId] =
                    state.Pending.UrbanBarbarian,
                [FeatureModuleConfiguration.BodyguardFeatsId] =
                    state.Pending.BodyguardFeats,
                [FeatureModuleConfiguration
                    .ProtectionFromAlignmentControlImmunityId] =
                    state.Pending.ProtectionFromAlignmentControlImmunity,
                [FeatureModuleConfiguration.ElementalRacesId] =
                    state.Pending.ElementalRaces,
                [FeatureModuleConfiguration.TeleportationSpellsId] =
                    state.Pending.TeleportationSpells,
                [FeatureModuleConfiguration.MagicCircleSpellsId] =
                    state.Pending.MagicCircleSpells,
                [ShowOriginalSummonElementalId] = state.ShowOriginalSummonElemental,
                [TurnUndeadId] = state.PendingTurnUndead,
                [BlackTentaclesId] = state.PendingBlackTentacles
            };
            string temporary = state.Path + ".tmp";
            string backup = state.Path + ".previous";
            File.WriteAllText(temporary, root.ToString(Formatting.Indented));
            try
            {
                if (File.Exists(state.Path)) File.Replace(temporary, state.Path, backup, true);
                else File.Move(temporary, state.Path);
                state.MarkSaved();
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }

        private static bool ReadDefaultOn(JObject root, string key)
        {
            JToken token = root[key];
            if (token == null) return true;
            if (token.Type != JTokenType.Boolean)
                throw new JsonException("Feature-module key '" + key + "' must be boolean.");
            return token.Value<bool>();
        }

        private static bool ReadDefaultOff(JObject root, string key)
        {
            JToken token = root[key];
            if (token == null) return false;
            if (token.Type != JTokenType.Boolean)
                throw new JsonException("Feature-module key '" + key + "' must be boolean.");
            return token.Value<bool>();
        }

        private static JObject ReadSettings(string json, string path)
        {
            try
            {
                using (JsonTextReader reader = CreateSettingsReader(json))
                {
                    JObject root = JObject.Load(reader);
                    ReadTrailingCommentsToEnd(reader);
                    return root;
                }
            }
            catch (JsonReaderException)
            {
                // The installed reader may reject a valid JSON number before
                // returning the object's schema. Inspect it without narrowing
                // the original number tokens before considering recovery.
                string newerSchema = FindFutureSchema(json);
                if (newerSchema != null)
                    throw NewerSchemaFailure(newerSchema, path);
                throw;
            }
        }

        private static string FindFutureSchema(string json)
        {
            var numbers = new List<string>();
            string normalized = NormalizeRecoveryNumbers(json, numbers);
            if (normalized == null || numbers.Count == 0) return null;

            try
            {
                using (JsonTextReader reader = CreateSettingsReader(normalized))
                {
                    if (!reader.Read() || reader.TokenType != JsonToken.StartObject) return null;
                    int numberIndex = 0;
                    bool expectSchemaValue = false;
                    bool sawSchema = false;
                    string schema = null;
                    while (reader.Read())
                    {
                        // The numeric recovery pass still requires a strict JSON object.
                        // Only the suffix follows the normal reader's comment convention.
                        if (reader.TokenType == JsonToken.Undefined ||
                            reader.TokenType == JsonToken.Comment) return null;
                        string number = null;
                        if (reader.TokenType == JsonToken.Integer)
                        {
                            if (numberIndex >= numbers.Count) return null;
                            number = numbers[numberIndex++];
                        }
                        if (expectSchemaValue)
                        {
                            schema = number;
                            expectSchemaValue = false;
                        }
                        if (reader.TokenType == JsonToken.PropertyName &&
                            reader.Depth == 1 && (string)reader.Value == "schemaVersion")
                        {
                            if (sawSchema) return null;
                            sawSchema = true;
                            expectSchemaValue = true;
                        }
                        if (reader.TokenType == JsonToken.EndObject && reader.Depth == 0)
                        {
                            ReadTrailingCommentsToEnd(reader);
                            if (numberIndex != numbers.Count ||
                                string.IsNullOrEmpty(schema)) return null;
                            foreach (char digit in schema)
                                if (digit < '0' || digit > '9') return null;
                            return IsFutureSchema(schema, out _) ? schema : null;
                        }
                    }
                }
            }
            catch (JsonReaderException)
            {
                return null;
            }
            return null;
        }

        private static void ReadTrailingCommentsToEnd(JsonTextReader reader)
        {
            while (reader.Read())
            {
                if (reader.TokenType != JsonToken.Comment)
                    throw new JsonReaderException("Additional text after the feature-module settings object.");
            }
        }

        private static JsonTextReader CreateSettingsReader(string json)
        {
            // Settings contain no date fields. Unknown JSON strings must not
            // be converted into timestamps before the schema is classified.
            return new JsonTextReader(new StringReader(json))
            {
                DateParseHandling = DateParseHandling.None
            };
        }

        private static string NormalizeRecoveryNumbers(string json, List<string> numbers)
        {
            // Keep the original structure, keys, and string values. The same
            // JSON reader checks structure and escape decoding on the result.
            var normalized = new StringBuilder(json.Length);
            char previous = '\0';
            for (int offset = 0; offset < json.Length;)
            {
                Match token = RecoveryToken.Match(json, offset);
                if (!token.Success) return null;
                char first = json[offset];
                offset += token.Length;
                if (first == ':' && previous != '"') return null;
                if ((first == '}' || first == ']') && previous == ',') return null;
                if (" \t\r\n".IndexOf(first) < 0) previous = first;

                if (token.Groups["number"].Success)
                {
                    numbers.Add(token.Value);
                    normalized.Append('0');
                }
                else
                    normalized.Append(json, token.Index, token.Length);
            }
            return normalized.ToString();
        }

        private static int ReadSchema(JToken token, string path)
        {
            if (token == null) return 0;
            if (token.Type != JTokenType.Integer)
                throw new JsonException("Feature-module key 'schemaVersion' must be integer.");

            // Preserve the found value even when it cannot fit in an Int32.
            string found = token.ToString(Formatting.None);
            if (found.StartsWith("-", StringComparison.Ordinal))
                throw new JsonException("Unsupported feature-module settings schema " + found + ".");
            int schema;
            if (IsFutureSchema(found, out schema))
                throw NewerSchemaFailure(found, path);
            return schema;
        }

        private static bool IsFutureSchema(string found, out int schema)
        {
            return !int.TryParse(found, NumberStyles.None, CultureInfo.InvariantCulture,
                out schema) || schema > CurrentSchemaVersion;
        }

        private static UnsupportedFeatureModuleSchemaException NewerSchemaFailure(string found, string path)
        {
            return new UnsupportedFeatureModuleSchemaException(
                "Found feature-module settings schema " + found +
                " at '" + Path.GetFullPath(path) + "'. This build supports schema " +
                CurrentSchemaVersion.ToString(CultureInfo.InvariantCulture) +
                ". Keep the newer file. To start with defaults, move it to a backup " +
                "location or rename it so FeatureModules.json is absent, then restart the game.");
        }

        private sealed class UnsupportedFeatureModuleSchemaException : JsonException
        {
            internal UnsupportedFeatureModuleSchemaException(string message) :
                base(message) { }
        }
    }
}
