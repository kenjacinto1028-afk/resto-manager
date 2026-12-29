using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>
    /// "Where do saves live?" as a tiny interface, so Core never touches the disk itself.
    /// In Unity the implementation is FileSaveStore (writes into persistentDataPath/saves);
    /// the tests use <see cref="MemorySaveStore"/>. A name is a slot such as "autosave" or "slot1".
    /// </summary>
    public interface ISaveStore
    {
        /// <summary>Is there a save with this name?</summary>
        bool Exists(string name);
        /// <summary>The JSON text, or null if there is none.</summary>
        string Read(string name);
        /// <summary>The previous version of the save (the ".bak" file), or null.</summary>
        string ReadBackup(string name);
        /// <summary>Write safely: a crash in the middle must never destroy the old save.</summary>
        void Write(string name, string json);
        void Delete(string name);
    }

    /// <summary>A store that keeps everything in memory (for tests).</summary>
    public sealed class MemorySaveStore : ISaveStore
    {
        private readonly Dictionary<string, string> _files = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _backups = new Dictionary<string, string>();

        public bool Exists(string name) { return _files.ContainsKey(name); }
        public string Read(string name) { string s; return _files.TryGetValue(name, out s) ? s : null; }
        public string ReadBackup(string name) { string s; return _backups.TryGetValue(name, out s) ? s : null; }

        public void Write(string name, string json)
        {
            string old;
            if (_files.TryGetValue(name, out old)) _backups[name] = old;
            _files[name] = json;
        }

        public void Delete(string name) { _files.Remove(name); _backups.Remove(name); }
    }
}
