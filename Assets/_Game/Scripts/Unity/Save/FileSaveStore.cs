using System;
using System.IO;
using Cafe.Core;

namespace Cafe.Unity
{
    /// <summary>
    /// Saves games as JSON files in a folder (in Unity: Application.persistentDataPath/saves).
    /// Writing is crash-safe (ARCHITECTURE §4): the new text goes to "name.json.tmp" first, the old
    /// file is kept as "name.json.bak", and only then the tmp file takes the real name.
    /// This class does not use any Unity API (the folder is passed in), so it can be tested outside Unity.
    /// </summary>
    public sealed class FileSaveStore : ISaveStore
    {
        private readonly string _folder;

        public FileSaveStore(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(_folder);
        }

        public string Folder { get { return _folder; } }

        private string PathOf(string name) { return Path.Combine(_folder, name + ".json"); }

        public bool Exists(string name) { return File.Exists(PathOf(name)) || File.Exists(PathOf(name) + ".bak"); }

        public string Read(string name)
        {
            string p = PathOf(name);
            return File.Exists(p) ? File.ReadAllText(p) : null;
        }

        public string ReadBackup(string name)
        {
            string p = PathOf(name) + ".bak";
            return File.Exists(p) ? File.ReadAllText(p) : null;
        }

        public void Write(string name, string json)
        {
            Directory.CreateDirectory(_folder);
            string path = PathOf(name);
            string tmp = path + ".tmp";
            string bak = path + ".bak";
            File.WriteAllText(tmp, json);
            if (File.Exists(path))
            {
                if (File.Exists(bak)) File.Delete(bak);
                File.Move(path, bak);
            }
            File.Move(tmp, path);
        }

        public void Delete(string name)
        {
            string p = PathOf(name);
            if (File.Exists(p)) File.Delete(p);
            if (File.Exists(p + ".bak")) File.Delete(p + ".bak");
            if (File.Exists(p + ".tmp")) File.Delete(p + ".tmp");
        }
    }
}
