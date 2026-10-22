// Minimal stub of com.unity.test-framework runtime API (offline type-check only).
using System;
namespace UnityEngine.TestTools
{
    [AttributeUsage(AttributeTargets.Method)] public class UnityTestAttribute : NUnit.Framework.TestAttribute { }
    [AttributeUsage(AttributeTargets.Method)] public class UnitySetUpAttribute : NUnit.Framework.SetUpAttribute { }
    [AttributeUsage(AttributeTargets.Method)] public class UnityTearDownAttribute : NUnit.Framework.TearDownAttribute { }
    public static class LogAssert
    {
        public static bool ignoreFailingMessages { get; set; }
        public static void Expect(LogType type, string message) { }
        public static void Expect(LogType type, System.Text.RegularExpressions.Regex message) { }
        public static void NoUnexpectedReceived() { }
    }
}
