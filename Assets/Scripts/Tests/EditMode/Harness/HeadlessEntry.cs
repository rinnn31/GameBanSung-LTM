#if SIMULATION_HEADLESS
// Only the managed test runner defines this symbol. Production and EditMode tests
// use Unity's native ScriptableObject implementation. Vector/math/rect types are
// still loaded from UnityEngine.CoreModule in the managed runner.
namespace UnityEngine {
    public class Object {
        public static void DestroyImmediate(Object value) { }
    }
    public class ScriptableObject : Object {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }
}
public static class HeadlessEntry {
    public static int Main(string[] args) => new NUnitLite.AutoRun().Execute(args);
}
#endif
