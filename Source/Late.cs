using System;
using System.Collections.Generic;
using System.Reflection;

namespace Megastructures
{
    /// <summary>
    /// Late-bound access to game members, resolved by name as either field or property.
    /// Used for the few members whose exact shape could differ between KSP builds.
    /// </summary>
    public static class Late
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        static readonly Dictionary<string, MemberInfo> cache = new Dictionary<string, MemberInfo>();

        static MemberInfo Find(Type t, string name)
        {
            string key = t.FullName + "." + name;
            MemberInfo m;
            if (cache.TryGetValue(key, out m)) return m;
            for (Type b = t; b != null && m == null; b = b.BaseType)
            {
                m = b.GetField(name, All);
                if (m == null) m = b.GetProperty(name, All);
            }
            if (m == null) throw new MissingMemberException(t.FullName, name);
            return cache[key] = m;
        }

        static object Read(MemberInfo m, object o)
        {
            FieldInfo f = m as FieldInfo;
            return f != null ? f.GetValue(o) : ((PropertyInfo)m).GetValue(o, null);
        }

        public static object Get(object o, string name) { return Read(Find(o.GetType(), name), o); }
        public static object GetStatic(Type t, string name) { return Read(Find(t, name), null); }

        public static void Set(object o, string name, object value)
        {
            MemberInfo m = Find(o.GetType(), name);
            FieldInfo f = m as FieldInfo;
            if (f != null) f.SetValue(o, value); else ((PropertyInfo)m).SetValue(o, value, null);
        }

        /// <summary>Calls the method with this name whose leading parameters fit; optional trailing ones use their defaults.</summary>
        static object Invoke(Type t, object target, string name, object[] args)
        {
            string key = t.FullName + "." + name + "/";
            foreach (object a in args) key += (a == null ? "null" : a.GetType().Name) + ",";
            MethodInfo hit;
            if (!methods.TryGetValue(key, out hit)) methods[key] = hit = Resolve(t, name, args);
            ParameterInfo[] ps = hit.GetParameters();
            object[] full = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++) full[i] = i < args.Length ? args[i] : ps[i].DefaultValue;
            return hit.Invoke(hit.IsStatic ? null : target, full);
        }

        static readonly Dictionary<string, MethodInfo> methods = new Dictionary<string, MethodInfo>();

        static MethodInfo Resolve(Type t, string name, object[] args)
        {
            for (Type b = t; b != null; b = b.BaseType)
                foreach (MethodInfo m in b.GetMethods(All | BindingFlags.DeclaredOnly))
                {
                    if (m.Name != name || m.IsGenericMethodDefinition) continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length < args.Length) continue;
                    bool ok = true;
                    for (int i = 0; i < ps.Length && ok; i++)
                    {
                        if (i >= args.Length) ok = ps[i].IsOptional;
                        else if (ps[i].ParameterType.IsByRef) ok = false;
                        else ok = args[i] == null ? !ps[i].ParameterType.IsValueType : ps[i].ParameterType.IsInstanceOfType(args[i]);
                    }
                    if (ok) return m;
                }
            throw new MissingMethodException(t.FullName, name);
        }

        public static object Call(object target, string name, params object[] args) { return Invoke(target.GetType(), target, name, args); }
        public static object CallStatic(Type t, string name, params object[] args) { return Invoke(t, null, name, args); }

        /// <summary>Enum value by name, so numeric values never get baked in.</summary>
        public static T E<T>(string name) { return (T)Enum.Parse(typeof(T), name); }
    }
}
