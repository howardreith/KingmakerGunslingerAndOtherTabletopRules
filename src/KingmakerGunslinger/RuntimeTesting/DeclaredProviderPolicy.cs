using Newtonsoft.Json.Linq;

namespace KingmakerGunslinger.RuntimeTesting
{
    /// <summary>The one parameter of the two Favored Class observers: which provider pair the runner says it has staged.</summary>
    internal static class DeclaredProviderPolicy
    {
        internal const string Parameter = "providerBuild";

        internal static bool IsDeclaration(string scenario, JObject parameters) =>
            (scenario == "observe-favored-class-contract" || scenario == "observe-favored-class-host-defects") &&
            parameters != null && parameters.Count == 1 && parameters[Parameter]?.Type == JTokenType.String &&
            ((string)parameters[Parameter] == "reference" || (string)parameters[Parameter] == "equivalent");
    }
}
