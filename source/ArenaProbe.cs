using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;

namespace CricketArena
{
    /// <summary>
    /// 4.29.18：只读探针。把自制武学需要的类型（Book / MartialModifyStat / MartialLevelupStat / GameStat）
    /// 的成员结构写到 CricketArena/custom_probe.txt，方便判断能不能在运行时凭空造一本武学。
    /// 不写任何数值、不碰存档。
    /// </summary>
    public static class ArenaProbe
    {
        public static void Run()
        {
            if (string.IsNullOrEmpty(Plugin.DataDir)) return;
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("CricketArena probe " + Plugin.Version + " @ " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("用途：确认自制武学所需的类型能否在运行时构造。本文件只读，不改数值、不碰存档。");
                sb.AppendLine();
                sb.AppendLine("探针版本：v2（4.29.19 追加等级数据 / 数值引用 / 枚举，用来判断能否凭空造武学）");
                sb.AppendLine();
                DumpBook(sb);
                DumpType(sb, "Mortal.Core.Book", AccessTools.TypeByName("Mortal.Core.Book"));
                DumpType(sb, "MartialLevelData（Book.LevelData 的元素，每级一条）", BookLevelData());
                DumpType(sb, "MartialModifyStat（武学每级修改项）", ModifyStat());
                DumpType(sb, "MartialStatReference（MartialModifyStat.Stat 的类型）", StatRef());
                DumpType(sb, "Mortal.Core.ItemData（Book 的基类）", AccessTools.TypeByName("Mortal.Core.ItemData"));
                DumpType(sb, "BookLevelStatConvertData", ConvertData());
                DumpType(sb, "Mortal.Core.GameStat", AccessTools.TypeByName("Mortal.Core.GameStat"));
                DumpEnum(sb, "MartialType", FieldType(AccessTools.TypeByName("Mortal.Core.Book"), "_martialType"));
                DumpEnum(sb, "MartialFactionType", FieldType(AccessTools.TypeByName("Mortal.Core.Book"), "_martialFaction"));
                DumpEnum(sb, "GameStat 的 StatType", FieldType(AccessTools.TypeByName("Mortal.Core.GameStat"), "StatType"));
                DumpType(sb, "Mortal.Core.MartialLevelupStat（4.29.18 探针没找到，再确认一次）", AccessTools.TypeByName("Mortal.Core.MartialLevelupStat"));
                ScanAssemblies(sb);
                string path = Path.Combine(Plugin.DataDir, "custom_probe.txt");
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                Plugin.Log.LogInfo("[probe] 已写出 " + path);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[probe] 失败: " + e);
            }
        }

        private static Type TypeOf(Func<Type> f)
        {
            try { return f(); } catch { return null; }
        }

        private static Type ModifyStat()
        {
            return TypeOf(() => typeof(BookInfo).GetField("Levels").FieldType.GetElementType().GetGenericArguments()[0]);
        }

        private static Type StatRef() { return FieldType(ModifyStat(), "_stat"); }
        private static Type BookLevelData() { return FieldType(AccessTools.TypeByName("Mortal.Core.Book"), "_martialLevelData"); }
        private static Type ConvertData() { return FieldType(AccessTools.TypeByName("Mortal.Core.Book"), "_relationStatConvert"); }

        /// <summary>取字段类型；数组 / 单参数泛型（List 之类）自动剥一层，方便 Book 的 _martialLevelData 直接拿到元素类型。</summary>
        private static Type FieldType(Type t, string name)
        {
            if (t == null) return null;
            try
            {
                var f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
                if (f == null) return null;
                Type ft = f.FieldType;
                if (ft.IsArray) return ft.GetElementType();
                if (ft.IsGenericType && ft.GetGenericArguments().Length == 1) return ft.GetGenericArguments()[0];
                return ft;
            }
            catch { return null; }
        }

        private static void DumpEnum(StringBuilder sb, string label, Type t)
        {
            sb.AppendLine("=== 枚举 " + label + " ===");
            if (t == null) { sb.AppendLine("(类型找不到)"); sb.AppendLine(); return; }
            if (!t.IsEnum) { sb.AppendLine("(不是枚举：" + t.FullName + ")"); sb.AppendLine(); return; }
            sb.AppendLine("FullName: " + t.FullName);
            string[] names = Enum.GetNames(t);
            Array vals = Enum.GetValues(t);
            for (int i = 0; i < names.Length; i++)
            {
                try { sb.AppendLine("  " + names[i] + " = " + Convert.ToInt64(vals.GetValue(i))); }
                catch { sb.AppendLine("  " + names[i]); }
            }
            sb.AppendLine();
        }

        private static void DumpBook(StringBuilder sb)
        {
            Type bookType = TypeOf(() => typeof(BookInfo).GetField("Book").FieldType);
            DumpType(sb, "Book", bookType);
            Type elem = TypeOf(() => typeof(BookInfo).GetField("Levels").FieldType.GetElementType().GetGenericArguments()[0]);
            sb.AppendLine("BookInfo.Levels 的元素类型：" + (elem == null ? "(拿不到)" : elem.FullName + " IsValueType=" + elem.IsValueType));
            sb.AppendLine();
        }

        private static void DumpType(StringBuilder sb, string label, Type t)
        {
            sb.AppendLine("=== " + label + " ===");
            if (t == null) { sb.AppendLine("(类型找不到)"); sb.AppendLine(); return; }
            sb.AppendLine("FullName: " + t.FullName);
            sb.AppendLine("Assembly: " + (t.Assembly != null ? t.Assembly.GetName().Name : "?"));
            sb.AppendLine("IsValueType: " + t.IsValueType + "  IsAbstract: " + t.IsAbstract + "  IsSealed: " + t.IsSealed);
            sb.AppendLine("BaseType: " + (t.BaseType != null ? t.BaseType.FullName : "?"));
            sb.AppendLine("-- 构造器 --");
            var ctors = t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (ctors.Length == 0) sb.AppendLine("(没有可用构造器)");
            for (int i = 0; i < ctors.Length; i++) sb.AppendLine("  " + Sig(ctors[i]));
            sb.AppendLine("-- 字段 --");
            var fields = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            for (int i = 0; i < fields.Length; i++)
            {
                var f = fields[i];
                sb.AppendLine("  " + (f.IsStatic ? "static " : "") + TypeName(f.FieldType) + " " + f.Name
                    + "  [public=" + f.IsPublic + " initonly=" + f.IsInitOnly + "]");
            }
            sb.AppendLine("-- 属性 --");
            var props = t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            for (int i = 0; i < props.Length; i++)
            {
                var p = props[i];
                sb.AppendLine("  " + TypeName(p.PropertyType) + " " + p.Name + " { get=" + (p.GetMethod != null) + " set=" + (p.SetMethod != null) + " }");
            }
            sb.AppendLine("-- 方法 --");
            var methods = t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            for (int i = 0; i < methods.Length; i++)
            {
                var m = methods[i];
                if (m.IsSpecialName) continue;
                sb.AppendLine("  " + Sig(m));
            }
            sb.AppendLine();
        }

        private static string Sig(MethodBase m)
        {
            var ps = m.GetParameters();
            var parts = new List<string>();
            for (int i = 0; i < ps.Length; i++) parts.Add(TypeName(ps[i].ParameterType) + " " + ps[i].Name);
            string ret = (m is MethodInfo mi) ? TypeName(mi.ReturnType) + " " : "";
            return ret + m.Name + "(" + string.Join(", ", parts.ToArray()) + ")";
        }

        private static string TypeName(Type t)
        {
            if (t == null) return "?";
            if (t.IsGenericType)
            {
                string n = t.Name;
                int cut = n.IndexOf('`');
                if (cut > 0) n = n.Substring(0, cut);
                var args = t.GetGenericArguments();
                var parts = new List<string>();
                for (int i = 0; i < args.Length; i++) parts.Add(TypeName(args[i]));
                return n + "<" + string.Join(", ", parts.ToArray()) + ">";
            }
            return t.Name;
        }

        /// <summary>把所有程序集里名字带 MartialModify / MartialLevelup / LevelUpStat 的类型也列一遍，防止找错命名空间。</summary>
        private static void ScanAssemblies(StringBuilder sb)
        {
            sb.AppendLine("=== 名字里带 MartialModify / MartialLevelup 的类型 ===");
            var asms = AppDomain.CurrentDomain.GetAssemblies();
            int hits = 0;
            for (int a = 0; a < asms.Length; a++)
            {
                Type[] types;
                try { types = asms[a].GetTypes(); } catch { continue; }
                for (int i = 0; i < types.Length; i++)
                {
                    string n = types[i].Name ?? "";
                    if (n.IndexOf("MartialModify", StringComparison.OrdinalIgnoreCase) < 0
                        && n.IndexOf("MartialLevelup", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    sb.AppendLine("  " + types[i].FullName + "  [" + asms[a].GetName().Name + "]  IsValueType=" + types[i].IsValueType);
                    hits++;
                }
            }
            if (hits == 0) sb.AppendLine("  (一个都没找到)");
            sb.AppendLine();
        }
    }
}
