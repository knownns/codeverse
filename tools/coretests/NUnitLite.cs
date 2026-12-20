// Unity olmadan nüvə testlərini Mono/.NET ilə işə salmaq üçün minimal NUnit uyğun qat.
// Unity Test Runner-də real NUnit istifadə olunur; bu fayl yalnız CI və lokal yoxlama üçündür.
using System;
using System.Linq;
using System.Reflection;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Class)] public class TestFixtureAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class TestAttribute : Attribute { }

    public class AssertionException : Exception { public AssertionException(string m) : base(m) { } }

    public static class Assert
    {
        static void Check(bool ok, string msg, string detail)
        {
            if (!ok) throw new AssertionException((msg ?? "") + " " + detail);
        }
        public static void IsTrue(bool c, string m = null) { Check(c, m, "Gözlənilən: true"); }
        public static void IsFalse(bool c, string m = null) { Check(!c, m, "Gözlənilən: false"); }
        public static void IsNull(object o, string m = null) { Check(o == null, m, "Gözlənilən: null, alınan: " + o); }
        public static void IsNotNull(object o, string m = null) { Check(o != null, m, "Gözlənilən: null deyil"); }
        public static void AreEqual(object e, object a, string m = null) { Check(Equals(e, a), m, "Gözlənilən: " + e + ", alınan: " + a); }
        public static void AreEqual(double e, double a, double delta, string m = null) { Check(Math.Abs(e - a) <= delta, m, "Gözlənilən: " + e + ", alınan: " + a); }
        public static void AreNotEqual(object e, object a, string m = null) { Check(!Equals(e, a), m, "Fərqli olmalıdır: " + a); }
        public static void Greater(double a, double b, string m = null) { Check(a > b, m, a + " > " + b + " deyil"); }
        public static void GreaterOrEqual(double a, double b, string m = null) { Check(a >= b, m, a + " >= " + b + " deyil"); }
        public static void Less(double a, double b, string m = null) { Check(a < b, m, a + " < " + b + " deyil"); }
        public static void Fail(string m) { throw new AssertionException(m); }
    }
}

public static class CoreTestRunner
{
    public static int Main()
    {
        int passed = 0, failed = 0;
        var types = Assembly.GetExecutingAssembly().GetTypes()
            .Where(t => t.GetCustomAttributes(typeof(NUnit.Framework.TestFixtureAttribute), false).Length > 0);
        foreach (var t in types)
        {
            foreach (var m in t.GetMethods().Where(x => x.GetCustomAttributes(typeof(NUnit.Framework.TestAttribute), false).Length > 0))
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    m.Invoke(Activator.CreateInstance(t), null);
                    passed++;
                    Console.WriteLine("  OK   " + t.Name + "." + m.Name + " (" + sw.ElapsedMilliseconds + " ms)");
                }
                catch (TargetInvocationException ex)
                {
                    failed++;
                    Console.WriteLine("  FAIL " + t.Name + "." + m.Name + ": " + ex.InnerException.Message);
                    Console.WriteLine(ex.InnerException.StackTrace);
                }
            }
        }
        Console.WriteLine("Nəticə: " + passed + " uğurlu, " + failed + " uğursuz");
        return failed == 0 ? 0 : 1;
    }
}
