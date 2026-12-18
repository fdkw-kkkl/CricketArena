using System;
using System.Reflection;

namespace CricketArena
{
    /// <summary>
    /// 4.29.47：联机随机替换的纯反射分类器。单独放在不依赖 Harmony 的文件里，
    /// 这样联机测试工程也能直接验证 Unity 随机属性/重载的签名识别。
    /// </summary>
    internal enum NetRandomCall
    {
        None,
        Value,
        RangeFloat,
        RangeInt
    }

    internal static class NetRandomPolicy
    {
        /// <summary>
        /// 只认 UnityEngine.Random.value 与它的两个游戏用 Range 重载。
        /// 参数类型必须直接比较，不能拿 ParameterType.Name 拼键：
        /// float/int 的反射名称实际是 Single/Int32。
        /// </summary>
        public static NetRandomCall Classify(MethodInfo method)
        {
            if (method == null || method.DeclaringType != typeof(UnityEngine.Random)) return NetRandomCall.None;
            var parameters = method.GetParameters();
            if (method.Name == "get_value" && parameters.Length == 0) return NetRandomCall.Value;
            if (method.Name == "Range" && parameters.Length == 2)
            {
                Type a = parameters[0].ParameterType;
                Type b = parameters[1].ParameterType;
                if (a == typeof(float) && b == typeof(float)) return NetRandomCall.RangeFloat;
                if (a == typeof(int) && b == typeof(int)) return NetRandomCall.RangeInt;
            }
            return NetRandomCall.None;
        }
    }
}
