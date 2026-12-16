using System;
using System.Collections;
using System.Linq;
using System.Reflection;

namespace CricketArena
{
    /// <summary>
    /// Creates the compiler-generated iterator state machine of a coroutine method directly.
    /// Harmony patches the outer method, but the nested state machine's MoveNext stays
    /// untouched, so this gives us the real original coroutine without recursion.
    /// </summary>
    public static class Routines
    {
        public static IEnumerator Create(object instance, string methodName, params object[] args)
        {
            if (instance == null)
            {
                Plugin.Log.LogError("Routines.Create null instance for " + methodName);
                return null;
            }

            Type type = instance.GetType();
            MethodInfo method = type.GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (method == null)
            {
                Plugin.Log.LogError("Routines: method not found " + type.Name + "." + methodName);
                return null;
            }

            Type[] nested = type.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public);
            Type machine = nested.FirstOrDefault(t => t.Name.StartsWith("<" + methodName + ">d__", StringComparison.Ordinal));
            if (machine == null)
            {
                Plugin.Log.LogError("Routines: state machine not found " + type.Name + "." + methodName);
                return null;
            }

            object sm;
            try
            {
                sm = System.Runtime.Serialization.FormatterServices.GetUninitializedObject(machine);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Routines: create failed " + machine.Name + " " + e.Message);
                return null;
            }

            FieldInfo self = machine.GetField("<>4__this", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (self != null) self.SetValue(sm, instance);

            ParameterInfo[] ps = method.GetParameters();
            for (int i = 0; i < ps.Length && i < args.Length; i++)
            {
                FieldInfo f = machine.GetField(ps[i].Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) f.SetValue(sm, args[i]);
            }

            return sm as IEnumerator;
        }
    }
}
