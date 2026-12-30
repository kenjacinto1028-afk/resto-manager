using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Text;
using Newtonsoft.Json.Linq;

namespace Cafe.Core
{
    /// <summary>
    /// "Save and continue later": a copy of the whole running game, taken in the middle of a day. It walks every field,
    /// so new game features are included by themselves. Things from the fixed rule tables are written as "which one",
    /// delegates are left out (they are rebuilt when first used), and events start with no listeners.
    /// A copy only loads into the same build of the game: if any field changed, reading throws and the morning save is used.
    /// </summary>
    internal static class ResumeCodec
    {
        private const byte Null = 0, Ref = 1, Static = 2, New = 3;
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static string Write(object root)
        {
            using (MemoryStream mem = new MemoryStream())
            {
                using (GZipStream zip = new GZipStream(mem, CompressionMode.Compress, true))
                using (BinaryWriter w = new BinaryWriter(zip, Encoding.UTF8))
                {
                    w.Write(EnumList());
                    new Writer(w).Value(root, typeof(object));
                }
                return Convert.ToBase64String(mem.ToArray());
            }
        }

        public static object Read(string data)
        {
            using (MemoryStream mem = new MemoryStream(Convert.FromBase64String(data)))
            using (GZipStream zip = new GZipStream(mem, CompressionMode.Decompress))
            using (BinaryReader r = new BinaryReader(zip, Encoding.UTF8))
            {
                if (r.ReadString() != EnumList()) throw new InvalidDataException("The game changed since this was saved.");
                return new Reader(r).Value(typeof(object));
            }
        }

        /// <summary>Enums are stored as numbers, so their lists must match too.</summary>
        private static string EnumList()
        {
            Type[] types = typeof(ResumeCodec).Assembly.GetTypes();
            Array.Sort(types, (a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            StringBuilder b2 = new StringBuilder();
            foreach (Type t in types)
                if (t.IsEnum && t.Namespace == "Cafe.Core") b2.Append(t.FullName).Append('=').Append(string.Join(",", Enum.GetNames(t))).Append(';');
            return b2.ToString();
        }

        private static List<FieldInfo> FieldsOf(Type t)
        {
            List<FieldInfo> l = new List<FieldInfo>();
            for (; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
            {
                FieldInfo[] own = t.GetFields(Fields);
                Array.Sort(own, (a, b) => string.CompareOrdinal(a.Name, b.Name));
                for (int i = 0; i < own.Length; i++) if (!typeof(Delegate).IsAssignableFrom(own[i].FieldType)) l.Add(own[i]);
            }
            return l;
        }

        private static string Shape(Type t)
        {
            StringBuilder b = new StringBuilder();
            foreach (FieldInfo f in FieldsOf(t)) b.Append(f.Name).Append(':').Append(f.FieldType.Name).Append(';');
            return b.ToString();
        }

        private static bool IsValue(Type t) { return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal); }

        private static Type Generic(Type t) { return t.IsGenericType ? t.GetGenericTypeDefinition() : null; }

        private static bool IsMap(Type g) { return g == typeof(Dictionary<,>) || g == typeof(SortedDictionary<,>); }

        private static int ComparerCode(object collection)
        {
            PropertyInfo p = collection.GetType().GetProperty("Comparer");
            object c = p == null ? null : p.GetValue(collection, null);
            if (ReferenceEquals(c, StringComparer.Ordinal)) return 1;
            if (ReferenceEquals(c, StringComparer.OrdinalIgnoreCase)) return 2;
            return 0;
        }

        // ---------- the fixed rule tables ----------

        private static Dictionary<object, string> _paths;
        private static Dictionary<string, object> _byPath;

        private sealed class Same : IEqualityComparer<object>
        {
            public new bool Equals(object a, object b) { return ReferenceEquals(a, b); }
            public int GetHashCode(object o) { return RuntimeHelpers.GetHashCode(o); }
        }

        /// <summary>Everything reachable from a static readonly field of the game brain, each with a name.</summary>
        private static void IndexStatics()
        {
            _paths = new Dictionary<object, string>(new Same());
            _byPath = new Dictionary<string, object>(StringComparer.Ordinal);
            Type[] types = typeof(ResumeCodec).Assembly.GetTypes();
            Array.Sort(types, (a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            foreach (Type t in types)
            {
                if (t.Namespace != "Cafe.Core" || t.ContainsGenericParameters || t == typeof(ResumeCodec) || t.IsDefined(typeof(CompilerGeneratedAttribute), false)) continue;
                FieldInfo[] all = t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                Array.Sort(all, (a, b) => string.CompareOrdinal(a.Name, b.Name));
                foreach (FieldInfo f in all)
                    if (f.IsInitOnly) Index(f.GetValue(null), t.FullName + "." + f.Name);
            }
        }

        private static void Index(object o, string path)
        {
            if (o == null || o is Delegate) return;
            Type t = o.GetType();
            if (IsValue(t)) return;
            if (!t.IsValueType)
            {
                if (_paths.ContainsKey(o)) return;
                _paths[o] = path;
                _byPath[path] = o;
            }
            IDictionary d = o as IDictionary;
            if (d != null) { foreach (DictionaryEntry e in d) Index(e.Value, path + "[" + e.Key + "]"); return; }
            IList list = o as IList;
            if (list != null) { if (!t.IsArray || t.GetArrayRank() == 1) for (int i = 0; i < list.Count; i++) Index(list[i], path + "[" + i + "]"); return; }
            if (t.Namespace != "Cafe.Core") return;
            foreach (FieldInfo f in FieldsOf(t)) Index(f.GetValue(o), path + "." + f.Name);
        }

        // ---------- writing ----------

        private sealed class Writer
        {
            private readonly BinaryWriter _w;
            private readonly Dictionary<object, int> _seen = new Dictionary<object, int>(new Same());
            private readonly Dictionary<Type, int> _types = new Dictionary<Type, int>();

            public Writer(BinaryWriter w) { _w = w; if (_paths == null) IndexStatics(); }

            private void TypeRef(Type t)
            {
                int id;
                if (_types.TryGetValue(t, out id)) { _w.Write(id); return; }
                id = _types.Count;
                _types[t] = id;
                _w.Write(id);
                _w.Write(t.AssemblyQualifiedName);
                _w.Write(t.Namespace == "Cafe.Core" ? Shape(t) : "");
            }

            public void Value(object o, Type declared)
            {
                Type d = Nullable.GetUnderlyingType(declared);
                if (d != null) { _w.Write(o != null); if (o != null) Value(o, d); return; }
                if (declared.IsValueType) { Body(o, declared); return; }
                if (o == null || o is Delegate) { _w.Write(Null); return; }
                int id;
                if (_seen.TryGetValue(o, out id)) { _w.Write(Ref); _w.Write(id); return; }
                string path;
                if (_paths.TryGetValue(o, out path)) { _w.Write(Static); _w.Write(path); TypeRef(o.GetType()); return; }
                _w.Write(New);
                Type t = o.GetType();
                TypeRef(t);
                if (!t.IsValueType && t != typeof(string)) _seen[o] = _seen.Count;
                Body(o, t);
            }

            private void Body(object o, Type t)
            {
                if (t.IsEnum) _w.Write(Convert.ToInt64(o));
                else if (t == typeof(string)) _w.Write((string)o);
                else if (t == typeof(bool)) _w.Write((bool)o);
                else if (t == typeof(int)) _w.Write((int)o);
                else if (t == typeof(uint)) _w.Write((uint)o);
                else if (t == typeof(long)) _w.Write((long)o);
                else if (t == typeof(ulong)) _w.Write((ulong)o);
                else if (t == typeof(double)) _w.Write((double)o);
                else if (t == typeof(float)) _w.Write((float)o);
                else if (t == typeof(byte)) _w.Write((byte)o);
                else if (t == typeof(char)) _w.Write((char)o);
                else if (t == typeof(short)) _w.Write((short)o);
                else if (t == typeof(decimal)) _w.Write((decimal)o);
                else if (t.IsArray) WriteArray((Array)o, t);
                else if (typeof(JToken).IsAssignableFrom(t)) _w.Write(new JArray(((JToken)o).DeepClone()).ToString(Newtonsoft.Json.Formatting.None));
                else if (IsMap(Generic(t)))
                {
                    Type[] a = t.GetGenericArguments();
                    IDictionary d = (IDictionary)o;
                    _w.Write((byte)ComparerCode(o));
                    _w.Write(d.Count);
                    foreach (DictionaryEntry e in d) { Value(e.Key, a[0]); Value(e.Value, a[1]); }
                }
                else if (Generic(t) == typeof(List<>) || Generic(t) == typeof(HashSet<>) || Generic(t) == typeof(SortedSet<>) || Generic(t) == typeof(Queue<>) || Generic(t) == typeof(Stack<>))
                {
                    Type item = t.GetGenericArguments()[0];
                    List<object> items = new List<object>();
                    foreach (object x in (IEnumerable)o) items.Add(x);
                    if (Generic(t) == typeof(Stack<>)) items.Reverse();
                    _w.Write((byte)ComparerCode(o));
                    _w.Write(items.Count);
                    foreach (object x in items) Value(x, item);
                }
                else if (t == typeof(GameEvents)) { }
                else if (t.Namespace == "Cafe.Core" || t.Namespace == null || (t.IsValueType && Generic(t) != null))
                {
                    foreach (FieldInfo f in FieldsOf(t)) Value(f.GetValue(o), f.FieldType);
                }
                else throw new NotSupportedException("Cannot save a " + t.Name + " in the middle of a day.");
            }

            private void WriteArray(Array a, Type t)
            {
                _w.Write((byte)a.Rank);
                for (int r = 0; r < a.Rank; r++) _w.Write(a.GetLength(r));
                foreach (object x in a) Value(x, t.GetElementType());
            }
        }

        // ---------- reading ----------

        private sealed class Reader
        {
            private readonly BinaryReader _r;
            private readonly List<object> _seen = new List<object>();
            private readonly List<Type> _types = new List<Type>();

            public Reader(BinaryReader r) { _r = r; if (_paths == null) IndexStatics(); }

            private Type TypeRef()
            {
                int id = _r.ReadInt32();
                if (id < _types.Count) return _types[id];
                Type t = Type.GetType(_r.ReadString(), true);
                string shape = _r.ReadString();
                if (shape != (t.Namespace == "Cafe.Core" ? Shape(t) : "")) throw new InvalidDataException("The game changed since this was saved.");
                _types.Add(t);
                return t;
            }

            public object Value(Type declared)
            {
                Type d = Nullable.GetUnderlyingType(declared);
                if (d != null) return _r.ReadBoolean() ? Value(d) : null;
                if (declared.IsValueType) return Body(declared, false);
                byte tag = _r.ReadByte();
                if (tag == Null) return null;
                if (tag == Ref) return _seen[_r.ReadInt32()];
                if (tag == Static)
                {
                    string path = _r.ReadString();
                    Type st = TypeRef();
                    object found;
                    if (!_byPath.TryGetValue(path, out found) || found.GetType() != st) throw new InvalidDataException("The game rules changed since this was saved.");
                    return found;
                }
                Type t = TypeRef();
                return Body(t, !t.IsValueType && t != typeof(string));
            }

            private void Remember(bool remember, object o) { if (remember) _seen.Add(o); }

            private object Body(Type t, bool keep)
            {
                if (t.IsEnum) return Enum.ToObject(t, _r.ReadInt64());
                if (t == typeof(string)) return _r.ReadString();
                if (t == typeof(bool)) return _r.ReadBoolean();
                if (t == typeof(int)) return _r.ReadInt32();
                if (t == typeof(uint)) return _r.ReadUInt32();
                if (t == typeof(long)) return _r.ReadInt64();
                if (t == typeof(ulong)) return _r.ReadUInt64();
                if (t == typeof(double)) return _r.ReadDouble();
                if (t == typeof(float)) return _r.ReadSingle();
                if (t == typeof(byte)) return _r.ReadByte();
                if (t == typeof(char)) return _r.ReadChar();
                if (t == typeof(short)) return _r.ReadInt16();
                if (t == typeof(decimal)) return _r.ReadDecimal();
                if (t.IsArray) return ReadArray(t, keep);
                if (typeof(JToken).IsAssignableFrom(t))
                {
                    JToken token = JArray.Parse(_r.ReadString())[0];
                    Remember(keep, token);
                    return token;
                }
                Type g = Generic(t);
                if (IsMap(g) || g == typeof(List<>) || g == typeof(HashSet<>) || g == typeof(SortedSet<>) || g == typeof(Queue<>) || g == typeof(Stack<>))
                {
                    byte code = _r.ReadByte();
                    StringComparer c = code == 1 ? StringComparer.Ordinal : code == 2 ? StringComparer.OrdinalIgnoreCase : null;
                    object made = c == null ? Activator.CreateInstance(t) : Activator.CreateInstance(t, c);
                    Remember(keep, made);
                    int n = _r.ReadInt32();
                    Type[] a = t.GetGenericArguments();
                    if (IsMap(g))
                    {
                        IDictionary map = (IDictionary)made;
                        for (int i = 0; i < n; i++) { object key = Value(a[0]); map.Add(key, Value(a[1])); }
                        return made;
                    }
                    MethodInfo add = t.GetMethod(g == typeof(Queue<>) ? "Enqueue" : g == typeof(Stack<>) ? "Push" : "Add");
                    object[] one = new object[1];
                    for (int i = 0; i < n; i++) { one[0] = Value(a[0]); add.Invoke(made, one); }
                    return made;
                }
                if (t == typeof(GameEvents))
                {
                    GameEvents events = new GameEvents();
                    Remember(keep, events);
                    return events;
                }
                object o = FormatterServices.GetUninitializedObject(t);
                Remember(keep, o);
                foreach (FieldInfo f in FieldsOf(t)) f.SetValue(o, Value(f.FieldType));
                return o;
            }

            private object ReadArray(Type t, bool keep)
            {
                int rank = _r.ReadByte();
                int[] size = new int[rank];
                for (int i = 0; i < rank; i++) size[i] = _r.ReadInt32();
                Array a = Array.CreateInstance(t.GetElementType(), size);
                Remember(keep, a);
                int[] at = new int[rank];
                for (int k = 0; k < a.Length; k++)
                {
                    a.SetValue(Value(t.GetElementType()), at);
                    for (int i = rank - 1; i >= 0; i--) { if (++at[i] < size[i]) break; at[i] = 0; }
                }
                return a;
            }
        }
    }
}
