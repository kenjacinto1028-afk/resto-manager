using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>
    /// Upgrades old save files to the current format. Rule (ARCHITECTURE §4): whenever a change
    /// renames or removes a field, bump <c>Balance.Save.Version</c> and add ONE step "vN to vN+1"
    /// to the list below. A step receives the raw JSON object and edits it. New optional fields do
    /// not need a step: missing fields simply get their new-game default when loading.
    /// Version 1 is the first format, so there are no steps yet.
    /// </summary>
    internal static class Migrations
    {
        /// <summary>Steps[i] upgrades a file of version i+1 to version i+2.</summary>
        private static readonly List<Action<JObject>> Steps = new List<Action<JObject>>();

        /// <summary>Bring a parsed save up to the current version. False if it is from a newer game.</summary>
        internal static bool Upgrade(JObject root)
        {
            int version = root["version"] != null ? (int)root["version"] : 1;
            if (version > Balance.Save.Version) return false;
            while (version < Balance.Save.Version)
            {
                int idx = version - 1;
                if (idx >= 0 && idx < Steps.Count) Steps[idx](root);
                version++;
                root["version"] = version;
            }
            return true;
        }
    }
}
