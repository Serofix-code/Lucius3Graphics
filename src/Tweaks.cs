using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Lucius3Graphics
{
    // Changes settings by name ("settings.reflectionSettings.maxSteps") and remembers what the game had,
    // so everything can be put back exactly when the mod is turned off.
    internal class Tweaks
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        class Old { public UnityEngine.Object Target; public string Path; public object Value; }
        readonly Dictionary<string, Old> _old = new Dictionary<string, Old>();

        static object Read(object obj, string name, out Type type)
        {
            var t = obj.GetType();
            var f = t.GetField(name, All);
            if (f != null) { type = f.FieldType; return f.GetValue(obj); }
            var p = t.GetProperty(name, All);
            if (p != null) { type = p.PropertyType; return p.GetValue(obj, null); }
            throw new MissingMemberException(t.Name, name);
        }

        static void Write(object obj, string name, object value)
        {
            var t = obj.GetType();
            var f = t.GetField(name, All);
            if (f != null) { f.SetValue(obj, value); return; }
            t.GetProperty(name, All).SetValue(obj, value, null);
        }

        static object Fit(object value, Type type)
        {
            if (value == null || type.IsInstanceOfType(value)) return value;
            if (type.IsEnum) return value is string s ? Enum.Parse(type, s) : Enum.ToObject(type, value);
            return Convert.ChangeType(value, type, System.Globalization.CultureInfo.InvariantCulture);
        }

        public static object Get(object obj, string path)
        {
            foreach (var part in path.Split('.')) obj = Read(obj, part, out _);
            return obj;
        }

        // structs on the way are copied, changed and written back
        static object SetPath(object obj, string[] parts, int i, object value)
        {
            var now = Read(obj, parts[i], out var type);
            Write(obj, parts[i], i == parts.Length - 1 ? Fit(value, type) : SetPath(now, parts, i + 1, value));
            return obj;
        }

        public void Set(UnityEngine.Object target, string path, object value)
        {
            if (!target) return;
            try
            {
                string key = target.GetInstanceID() + ":" + path;
                var now = Get(target, path);
                if (!_old.ContainsKey(key)) _old[key] = new Old { Target = target, Path = path, Value = now };
                var want = Fit(value, now == null ? value.GetType() : now.GetType());
                if (Equals(now, want)) return;
                SetPath(target, path.Split('.'), 0, want);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Can't set " + target.GetType().Name + "." + path + ": " + e.Message); }
        }

        public void RestoreAll()
        {
            foreach (var o in _old.Values)
            {
                if (!o.Target) continue;
                try { SetPath(o.Target, o.Path.Split('.'), 0, o.Value); }
                catch (Exception e) { Plugin.Log.LogWarning("Can't restore " + o.Path + ": " + e.Message); }
            }
            _old.Clear();
        }
    }
}
