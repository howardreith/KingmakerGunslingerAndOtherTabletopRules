using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using KingmakerGunslinger.Firearms;

namespace KingmakerGunslinger.DomainTests
{
    internal static class FirearmFeatIconTests
    {
        internal static void NativeMonogramScopeIsExact()
        {
            var official = OfficialFirearmSupport.Kinds;
            string[] expected = { "P", "M", "B" };
            string letter;
            for (int index = 0; index < official.Length; index++)
            {
                Assertions.True(Feats.FirearmNativeMonogramPolicy.TryLetter(official[index], true, false, out letter) &&
                    letter == expected[index], "Integrated native firearm parameter lost its exact letter.");
                Assertions.True(Feats.FirearmNativeMonogramPolicy.TryLetter(official[index], false, true, out letter) &&
                    letter == expected[index], "Registered Rapid Reload child lost its exact letter.");
                Assertions.False(Feats.FirearmNativeMonogramPolicy.TryLetter(official[index], false, false, out letter),
                    "An unrelated firearm feature acquired the native override.");
            }
            foreach (var kind in new[] { FirearmKind.Unknown, FirearmKind.Rifle, FirearmKind.Revolver })
                Assertions.False(Feats.FirearmNativeMonogramPolicy.TryLetter(kind, true, true, out letter),
                    "A legacy or unrecognized firearm acquired the native override.");
        }

        internal static void OfficialSupportBoundaryIsExact()
        {
            FirearmKind[] expected = { FirearmKind.Pistol,
                FirearmKind.Musket, FirearmKind.Blunderbuss };
            FirearmKind[] official = OfficialFirearmSupport.Kinds;
            Assertions.True(official.SequenceEqual(expected),
                "Official firearm support is not exactly Pistol, Musket, and Blunderbuss.");
            Assertions.True(expected.All(OfficialFirearmSupport.IsOfficial),
                "An official firearm kind was rejected.");
            Assertions.False(OfficialFirearmSupport.IsOfficial(FirearmKind.Rifle) ||
                OfficialFirearmSupport.IsOfficial(FirearmKind.Revolver),
                "A legacy firearm returned to official support.");
            Assertions.True(OfficialFirearmSupport.IsLegacy(FirearmKind.Rifle) &&
                OfficialFirearmSupport.IsLegacy(FirearmKind.Revolver) &&
                OfficialFirearmSupport.IsRecognized(FirearmKind.Rifle) &&
                OfficialFirearmSupport.IsRecognized(FirearmKind.Revolver),
                "Legacy firearm recognition was not retained.");
            FirearmKind[] recognized = OfficialFirearmSupport.RecognizedKinds;
            Assertions.Equal(5, recognized.Length,
                "Stable firearm recognition identities changed.");
            official[0] = FirearmKind.Revolver;
            recognized[0] = FirearmKind.Unknown;
            Assertions.Equal(FirearmKind.Pistol,
                OfficialFirearmSupport.Kinds[0],
                "Official firearm storage was externally mutable.");
            Assertions.Equal(FirearmKind.Pistol,
                OfficialFirearmSupport.RecognizedKinds[0],
                "Recognized firearm storage was externally mutable.");

            string root = Environment.CurrentDirectory;
            string feat = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "Blueprints",
                "FirearmFeatBlueprints.cs"));
            string training = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "Blueprints",
                "GunTrainingBlueprints.cs"));
            string native = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "Feats",
                "NativeFirearmFeatIntegration.cs"));
            foreach (string source in new[] { feat, training })
            {
                Assertions.True(source.Contains("OfficialFirearmSupport.Kinds") &&
                    source.Contains("OfficialFirearmSupport.RecognizedKinds"),
                    "A player-facing firearm selection lacks the centralized boundary.");
            }
            Assertions.True(native.Contains("_publishedKinds") &&
                native.Contains("_recognizedKinds"),
                "Native feat menus do not separate publication from legacy recognition.");
        }

        internal static void NativeStylePublicationIsExact()
        {
            string root = Environment.CurrentDirectory;
            string[] keys = {
                "firearm-monogram-pistol", "firearm-monogram-musket",
                "firearm-monogram-blunderbuss", "rapid-reload" };
            var hashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string key in keys)
            {
                string path = Path.Combine(root, "assets", "game", "icons",
                    key + ".png");
                Assertions.True(File.Exists(path), "Feat icon is missing: " + key);
                byte[] bytes = File.ReadAllBytes(path);
                Assertions.True(bytes.Length > 24 && bytes[0] == 0x89 &&
                    bytes[1] == 0x50 && bytes[2] == 0x4e && bytes[3] == 0x47 &&
                    ReadBigEndian(bytes, 16) == 64 && ReadBigEndian(bytes, 20) == 64,
                    "Feat icon is not an exact 64-by-64 PNG: " + key);
                using (SHA256 sha = SHA256.Create())
                    hashes.Add(BitConverter.ToString(sha.ComputeHash(bytes)));
            }
            Assertions.Equal(keys.Length, hashes.Count,
                "Firearm monograms and Rapid Reload are not distinct assets.");
            foreach (string retired in new[] { "firearm-monogram-rifle",
                "firearm-monogram-revolver" })
                Assertions.False(File.Exists(Path.Combine(root, "assets", "game",
                    "icons", retired + ".png")),
                    "A retired player-facing selector icon returned: " + retired);
            string spec = File.ReadAllText(Path.Combine(root, "assets-source",
                "original-icons", "firearm-feats", "icon-spec.json"));
            foreach (string token in new[] { "\"schemaVersion\": 4",
                "\"P\"", "\"M\"", "\"B\"", "full-bleed",
                "\"bakedFrame\": false", "no baked border",
                "original System.Drawing vector paths", "#A6533F",
                "no blue corners", "retiredPlayerFacingAssets" })
                Assertions.True(spec.Contains(token),
                    "Editable icon specification lacks token: " + token);
            Assertions.False(spec.Contains("Segoe Script") ||
                spec.Contains("cornerBlue") || spec.Contains("\"Ri\"") ||
                spec.Contains("\"Rv\""),
                "Retired or rejected selector styling returned to the specification.");
            string wrapper = File.ReadAllText(Path.Combine(root, "tools",
                "New-FirearmFeatIcons.ps1"));
            Assertions.True(wrapper.Contains("icon-art/Export-IconPilot.ps1") &&
                !wrapper.Contains("-Mode Feat"),
                "Compatibility generator can still restore rejected runtime art.");
            string generator = File.ReadAllText(Path.Combine(root, "tools",
                "icon-art", "New-IconOverhaulAssets.ps1"));
            Assertions.True(generator.Contains("$Mode -eq 'All' -or $Mode -eq 'Feat'") &&
                generator.Contains("generation is retired"),
                "Legacy broad generation must fail before rewriting protected art.");
            string nativePresentation = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "Feats", "NativeFirearmFeatIntegration.cs"));
            Assertions.True(nativePresentation.Contains("new FeatureParam(parameter)") &&
                nativePresentation.Contains("displayName, FirearmFeatBlueprints.WeaponDescription(featIndex, kinds[index]), null,") &&
                nativePresentation.Contains("displayName.Substring(0, 1)"),
                "Native firearm menu must retain blueprint parameters and select P/M/B text.");
            foreach (string token in new[] { "Draw-SelectorField",
                "Draw-OriginalMonogram", "Draw-RapidReloadGlyph",
                "Get-MonogramTransform", "Get-MonogramAlphaBounds",
                "glyphAlphaBounds", "firearm-feat-icon-map.png",
                "HighQualityBicubic" })
                Assertions.True(generator.Contains(token),
                    "Deterministic icon-overhaul generator lacks: " + token);
            Assertions.False(generator.Contains("FillEllipse($badge") ||
                generator.Contains("cornerBlue") || generator.Contains("Segoe Script") ||
                generator.Contains("Draw-RapidReloadField") ||
                generator.Contains("$graphics.DrawRectangle($outer") ||
                generator.Contains("$graphics.DrawRectangle($inner") ||
                generator.Contains("$ornament = [Drawing.Pen]"),
                "Rejected badge, frame, ornament, font, or Rapid Reload card construction returned.");
            Assertions.True(spec.Contains(
                "transparent canvas matching neighboring vanilla feat glyphs"),
                "Rapid Reload does not declare the live-verified transparent feat-glyph treatment.");
            string publication = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "Blueprints", "ProjectAssetIcons.cs"));
            Assertions.True(publication.Contains("ApplyFirearmFeatIcons(feats)") &&
                publication.Contains("feats.WeaponFocusChoices") &&
                publication.Contains("feats.RapidReloadChoices") &&
                publication.Contains("feats.DependentChoices") &&
                publication.Contains("FirearmFeatIconKeys") &&
                publication.Contains("KMG_Icon_rapid-reload"),
                "Exact firearm choice-icon publication is incomplete.");
            Assertions.False(publication.Contains("firearm-monogram-rifle") ||
                publication.Contains("firearm-monogram-revolver"),
                "Retired monograms remain in runtime icon publication.");
            string runtime = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "RuntimeTesting", "RuntimeTestRunner.cs"));
            Assertions.True(runtime.Contains("firearm-feat-icon-map") &&
                runtime.Contains("nativeTopLevelIconsPreserved") &&
                runtime.Contains("rapidChoiceIconsExact"),
                "Guarded runtime does not inspect native menus and Rapid Reload icons.");
            string looseOutput = File.ReadAllText(Path.Combine(root, "scripts", "validate-build-output.ps1"));
            string package = File.ReadAllText(Path.Combine(root, "scripts", "validate-package.ps1"));
            var packagedKeys = ReadPackageIconKeys(root);
            Assertions.True(package.Contains("Get-KmgPackageIconKeys -IntegratedRecords $integratedIcons") &&
                package.Contains("$expected += @($iconNames | ForEach-Object"),
                "The package validator does not consume the shared icon inventory.");
            foreach (string key in keys.Take(3))
            {
                Assertions.True(looseOutput.Contains("'" + key + "'"),
                    "The build-output validator does not require icon " + key);
                Assertions.True(packagedKeys.Contains(key),
                    "The effective package inventory does not require icon " + key);
            }
            foreach (string retired in new[] { "firearm-monogram-rifle", "firearm-monogram-revolver" })
                Assertions.False(packagedKeys.Contains(retired),
                    "The effective package inventory requires a retired selector icon: " + retired);
            AssertRetiredSelectorsRejected(looseOutput, "$requiredIcons");
            AssertRetiredSelectorsRejected(package, "$iconNames");
        }

        private static HashSet<string> ReadPackageIconKeys(string root)
        {
            const string command = "$ErrorActionPreference = 'Stop'; . ./scripts/IconCatalog.Common.ps1; " +
                "$records = @(Get-KmgIntegratedIconRecords -RepositoryRoot (Get-Location).Path); " +
                "Get-KmgPackageIconKeys -IntegratedRecords $records";
            using (var shell = Process.Start(new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + command + "\"",
                WorkingDirectory = root,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }))
            {
                var output = shell.StandardOutput.ReadToEndAsync();
                var errors = shell.StandardError.ReadToEndAsync();
                if (!shell.WaitForExit(30000))
                {
                    shell.Kill();
                    throw new InvalidOperationException("Reading the effective package icon inventory timed out.");
                }
                Assertions.Equal(0, shell.ExitCode, "The shared icon inventory failed: " + errors.GetAwaiter().GetResult());
                return new HashSet<string>(output.GetAwaiter().GetResult()
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
            }
        }

        private static void AssertRetiredSelectorsRejected(string source, string listVariable)
        {
            int listStart = source.IndexOf(listVariable, StringComparison.Ordinal);
            int retiredCheck = source.IndexOf(
                "foreach ($name in @('firearm-monogram-rifle','firearm-monogram-revolver'))",
                StringComparison.Ordinal);
            Assertions.True(listStart >= 0 && retiredCheck > listStart &&
                source.Contains("Retired player-facing selector exists"),
                "The validator lacks the rejection for both retired selectors.");
            string requiredRegion = source.Substring(listStart, retiredCheck - listStart);
            Assertions.False(requiredRegion.Contains("firearm-monogram-rifle") ||
                requiredRegion.Contains("firearm-monogram-revolver"),
                "The validator explicitly requires a retired selector icon.");
        }

        internal static void RuntimeVisualEvidenceIsGuardedAndLive()
        {
            string root = Environment.CurrentDirectory;
            string scenario = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "RuntimeTesting",
                "IconOverhaulVisualEvidenceScenario.cs"));
            foreach (string token in new[] {
                "Width = 1920", "Height = 1200",
                "GetFullSelectionItems()", "RapidReloadChoices",
                "ProductionFirearms.Blunderbuss", "MagicFirearms.GenericEntries",
                "EasternWeapons.Named.Entries", "ElvenBranchedSpears.Named.Entries",
                "after-01-rapid-reload-feat-list.png",
                "after-02-rapid-reload-supported-choices.png",
                "after-03-weapon-focus-firearm-choices.png",
                "after-04-supported-firearm-items.png",
                "after-05-eastern-and-spear-items.png",
                "after-06-round2-weapon-focus-b-comparison.png",
                "after-07-round2-weapon-focus-mp-comparison.png",
                "after-08-round2-rapid-reload-shared-icons.png",
                "after-09-round2-cord-equipped.png",
                "after-10-round2-cord-inventory.png",
                "after-11-round2-native-belt-equipped.png",
                "SelectParameterRows", "Battle Axe", "Bite", "Long Bow",
                "Longspear", "Longsword", "Nodachi", "Punching Dagger",
                "value.Param != null",
                "BlueprintItemEquipmentBelt", "BeltOfConstitution2",
                "KMG_Icon_cord-of-stubborn-resolve",
                "ParameterFallbackIcon(match)",
                "parameter.Icon : new FeatureUIData(value.Feature, value.Param).Icon",
                "value.Param.WeaponCategory.HasValue",
                "ReferenceEquals(",
                "feats.WeaponFocusChoices[iconIndex].Icon",
                "feats.DependentChoices.All", "64f, 64f", "128f, 128f",
                "records.Count == 11",
                "supporting visual evidence only", "Camera", "RenderTexture" })
                Assertions.True(scenario.Contains(token),
                    "Runtime icon evidence lacks: " + token);
            Assertions.False(scenario.Contains("ScreenCapture") ||
                scenario.Contains("Input.") || scenario.Contains("SendKeys") ||
                scenario.Contains("SaveGame") || scenario.Contains("LoadGame"),
                "Runtime visual evidence introduced UI input, screen navigation, or save access.");

            string polishEvidence = File.ReadAllText(Path.Combine(root,
                "tools", "icon-art", "New-IconPolishRound2Evidence.ps1"));
            foreach (string token in new[] {
                "originals\\01_cord_current_equipped.png",
                "originals\\02_native_belt_reference_ornate.png",
                "originals\\03_native_belt_reference_buckle.png",
                "originals\\04_firearm_category_blunderbuss_reference.png",
                "originals\\05_firearm_category_musket_pistol_reference.png",
                "crops\\01_cord_current_top_down_circle.png",
                "crops\\02_native_belt_reference_shallow_oblique.png",
                "crops\\03_native_belt_reference_front_depth.png",
                "crops\\04_blunderbuss_vs_battle_axe_and_bite.png",
                "crops\\05_musket_pistol_vs_native_category_icons.png",
                "selectorJudgmentSizes = @(64, 32)",
                "cordJudgmentSizes = @(128, 64)",
                "exact-size-preview.png",
                "runtime-after", "Copy-Item -LiteralPath",
                "sourceRecord.sha256" })
                Assertions.True(polishEvidence.Contains(token),
                    "Round 2 evidence pipeline lacks: " + token);
            Assertions.False(polishEvidence.Contains("ScreenCapture") ||
                polishEvidence.Contains("SendKeys"),
                "Round 2 evidence curation must not navigate the native UI.");

            string catalog = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "RuntimeTesting",
                "RuntimeTestScenarioCatalog.cs"));
            string runner = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "RuntimeTesting",
                "RuntimeTestRunner.cs"));
            string automation = File.ReadAllText(Path.Combine(root, "scripts",
                "RuntimeAutomation.Common.ps1"));
            string project = File.ReadAllText(Path.Combine(root, "src",
                "KingmakerGunslinger", "KingmakerGunslinger.csproj"));
            Assertions.True(catalog.Contains("IconOverhaulVisualEvidence") &&
                catalog.Contains("icon-overhaul-visual-evidence") &&
                runner.Contains("IconOverhaulVisualEvidenceScenario.Run(") &&
                automation.Contains("'icon-overhaul-visual-evidence'") &&
                automation.Contains("ReadinessBehavior = 'mod-load'") &&
                project.Contains("IconOverhaulVisualEvidenceScenario.cs"),
                "Runtime icon evidence is not registered in every guarded layer.");
        }

        private static int ReadBigEndian(byte[] bytes, int offset)
        {
            return (bytes[offset] << 24) | (bytes[offset + 1] << 16) |
                (bytes[offset + 2] << 8) | bytes[offset + 3];
        }
    }
}
