using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Shader lookup that survives player builds. URP shaders are only referenced by runtime
    /// materials, so they are kept alive through small proxy materials in Resources.
    /// </summary>
    public static class Shaders
    {
        private static Shader lit;
        private static Shader unlit;
        private static Shader vertex;
        private static Shader shaft;

        public static Shader Lit
        {
            get
            {
                if (lit == null) lit = Find("Universal Render Pipeline/Lit", "Shaders/Lit");
                return lit;
            }
        }

        public static Shader Unlit
        {
            get
            {
                if (unlit == null) unlit = Find("Universal Render Pipeline/Unlit", "Shaders/Unlit");
                return unlit;
            }
        }

        public static Shader Vertex
        {
            get
            {
                if (vertex == null) vertex = Find("ChromaHide/VertexLit", "Shaders/Vertex");
                return vertex;
            }
        }

        public static Shader Shaft
        {
            get
            {
                if (shaft == null) shaft = Find("ChromaHide/Shaft", "Shaders/Shaft");
                return shaft;
            }
        }

        private static Shader Find(string name, string resource)
        {
            Shader shader = Shader.Find(name);
            if (shader != null) return shader;
            Material proxy = Resources.Load<Material>(resource);
            if (proxy != null) return proxy.shader;
            Debug.LogError("Missing shader: " + name);
            return Shader.Find("Unlit/Color");
        }
    }
}
