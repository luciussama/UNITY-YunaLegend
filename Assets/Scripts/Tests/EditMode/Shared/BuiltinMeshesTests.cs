using NUnit.Framework;
using UnityEngine;
using YunaLegend.Shared.Runtime;

namespace YunaLegend.Tests
{
    /// <summary>
    /// BuiltinMeshes deve reproduzir os bounds classicos do
    /// GameObject.CreatePrimitive: as meshes builtin de Sphere/Capsule/Plane
    /// tem tamanhos diferentes (Sphere 2x2x2) e, sem normalizacao, primitivas
    /// recriadas em runtime renderizariam em outra escala.
    /// </summary>
    [TestFixture]
    public class BuiltinMeshesTests
    {
        [TestCase(PrimitiveType.Sphere, 1f, 1f, 1f)]
        [TestCase(PrimitiveType.Capsule, 1f, 2f, 1f)]
        [TestCase(PrimitiveType.Cylinder, 1f, 2f, 1f)]
        [TestCase(PrimitiveType.Cube, 1f, 1f, 1f)]
        [TestCase(PrimitiveType.Plane, 10f, 0f, 10f)]
        [TestCase(PrimitiveType.Quad, 1f, 1f, 0f)]
        public void Get_ReturnsMeshWithCreatePrimitiveBounds(PrimitiveType type, float x, float y, float z)
        {
            Mesh mesh = BuiltinMeshes.Get(type);
            Assert.IsNotNull(mesh, $"Mesh builtin ausente para {type}");
            Vector3 size = mesh.bounds.size;
            Assert.AreEqual(x, size.x, 0.001f, $"{type} bounds.x");
            Assert.AreEqual(y, size.y, 0.001f, $"{type} bounds.y");
            Assert.AreEqual(z, size.z, 0.001f, $"{type} bounds.z");
        }

        [Test]
        public void Get_IsCachedPerType()
        {
            Assert.AreSame(BuiltinMeshes.Get(PrimitiveType.Sphere), BuiltinMeshes.Get(PrimitiveType.Sphere));
        }

        [Test]
        public void CreateVisual_HasMeshAndDefaultMaterial_WithoutCollider()
        {
            GameObject go = BuiltinMeshes.CreateVisual("ProvaVisual", PrimitiveType.Sphere, null);
            try
            {
                var filter = go.GetComponent<MeshFilter>();
                Assert.IsNotNull(filter);
                Assert.AreSame(BuiltinMeshes.Get(PrimitiveType.Sphere), filter.sharedMesh);

                var renderer = go.GetComponent<MeshRenderer>();
                Assert.IsNotNull(renderer);
                Assert.IsNotNull(renderer.sharedMaterial, "CreateVisual deve aplicar o material padrao");
                Assert.AreSame(BuiltinMeshes.DefaultMaterial, renderer.sharedMaterial);
                Color baseColor = renderer.sharedMaterial.HasProperty("_BaseColor")
                    ? renderer.sharedMaterial.GetColor("_BaseColor")
                    : renderer.sharedMaterial.GetColor("_Color");
                Assert.AreEqual(0.5f, baseColor.r, 0.001f, "Material padrao do CreatePrimitive e cinza medio");
                Assert.AreEqual(0.5f, baseColor.g, 0.001f);
                Assert.AreEqual(0.5f, baseColor.b, 0.001f);

                Assert.IsNull(go.GetComponent<Collider>(), "CreateVisual nao deve adicionar colisor");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
