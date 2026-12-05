using UnityEngine;

namespace CustomPrimitiveColliders
{
    [AddComponentMenu("CustomPrimitiveColliders/3D/Fan Cylinder Collider")]
    [RequireComponent(typeof(MeshCollider))]
    [ExecuteAlways]
    public class FanCylinderCollider : MonoBehaviour
    {
        [SerializeField] private float m_radius = 0.5f;
        [SerializeField] private float m_height = 1f;
        [SerializeField] private float m_fanAngle = 90f;
        [SerializeField] private int m_numVertices = 16;

        [System.NonSerialized] private Mesh m_mesh;

        public float Radius { get { return m_radius; } set { m_radius = value; Rebuild(); } }
        public float Height { get { return m_height; } set { m_height = value; Rebuild(); } }
        public float FanAngle { get { return m_fanAngle; } set { m_fanAngle = value; Rebuild(); } }
        public int NumVertices { get { return m_numVertices; } set { m_numVertices = value; Rebuild(); } }

        public void ReCreate(float radius, float height, float fanAngle, int numVertices)
        {
            m_radius = radius;
            m_height = height;
            m_fanAngle = fanAngle;
            m_numVertices = numVertices;
            Rebuild();
        }

        private void Reset()
        {
            Rebuild();
        }

        private void OnEnable()
        {
            Rebuild();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Wait until Unity is done validating before touching meshes/components.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null) Rebuild();
            };
        }
#endif

        private void OnDestroy()
        {
            if (m_mesh == null) return;
            if (Application.isPlaying) Destroy(m_mesh);
            else DestroyImmediate(m_mesh);
            m_mesh = null;
        }

        private void Rebuild()
        {
            m_radius = Mathf.Max(0.01f, m_radius);
            m_height = Mathf.Max(0.01f, m_height);
            m_fanAngle = Mathf.Clamp(m_fanAngle, 1f, 360f);
            m_numVertices = Mathf.Max(4, m_numVertices);

            if (m_mesh == null)
            {
                m_mesh = new Mesh();
                m_mesh.name = "FanCylinderColliderMesh";
                m_mesh.hideFlags = HideFlags.HideAndDontSave;
            }
            else
            {
                m_mesh.Clear();
            }

            int n = m_numVertices;
            bool full = m_fanAngle >= 360f;
            float step = m_fanAngle / (full ? n : (n - 1));
            float halfH = m_height * 0.5f;

            // 0 = bottom center, 1 = top center, then n bottom ring points, then n top ring points
            Vector3[] verts = new Vector3[2 + n * 2];
            verts[0] = new Vector3(0f, -halfH, 0f);
            verts[1] = new Vector3(0f, halfH, 0f);
            for (int i = 0; i < n; i++)
            {
                float a = step * i * Mathf.Deg2Rad;
                float x = Mathf.Cos(a) * m_radius;
                float z = Mathf.Sin(a) * m_radius;
                verts[2 + i] = new Vector3(x, -halfH, z);
                verts[2 + n + i] = new Vector3(x, halfH, z);
            }

            var tris = new System.Collections.Generic.List<int>();
            int segs = full ? n : n - 1;
            for (int k = 0; k < segs; k++)
            {
                int i = k;
                int j = (k + 1) % n;
                int bi = 2 + i, bj = 2 + j;
                int ti = 2 + n + i, tj = 2 + n + j;

                // outer wall
                tris.Add(bi); tris.Add(ti); tris.Add(tj);
                tris.Add(bi); tris.Add(tj); tris.Add(bj);
                // top cap
                tris.Add(1); tris.Add(tj); tris.Add(ti);
                // bottom cap
                tris.Add(0); tris.Add(bi); tris.Add(bj);
            }

            if (!full)
            {
                int b0 = 2, t0 = 2 + n;
                int bl = 2 + n - 1, tl = 2 + n + n - 1;
                // start flat face
                tris.Add(0); tris.Add(1); tris.Add(t0);
                tris.Add(0); tris.Add(t0); tris.Add(b0);
                // end flat face
                tris.Add(0); tris.Add(tl); tris.Add(1);
                tris.Add(0); tris.Add(bl); tris.Add(tl);
            }

            m_mesh.vertices = verts;
            m_mesh.triangles = tris.ToArray();
            m_mesh.RecalculateBounds();

            MeshCollider mc = GetComponent<MeshCollider>();
            if (mc == null) mc = gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = null;
            mc.sharedMesh = m_mesh;
        }
    }
}