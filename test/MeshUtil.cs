using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace Lambda.Test;

[TestClass]
public class MeshUtilTest {
  // This property is set by the test framework:
  // https://learn.microsoft.com/en-us/visualstudio/test/how-to-create-a-data-driven-unit-test?view=vs-2022#add-a-testcontext-to-the-test-class
  public TestContext TestContext { get; set; } = null!;

  [TestInitialize]
  public void Initialize() {}

  [TestMethod]
  public void GetFaceBoundsSingle() {
    Cuboidf bounds = new();
    float[] xyz = new float[3 * 15];
    xyz[4 * 3 + 0] = 5;
    xyz[4 * 3 + 1] = 6;
    xyz[4 * 3 + 2] = 7;
    MeshUtil.GetFaceBounds(bounds, xyz, 4, 5);
    Assert.AreEqual(5, bounds.X1);
    Assert.AreEqual(6, bounds.Y1);
    Assert.AreEqual(7, bounds.Z1);
    Assert.AreEqual(5, bounds.X2);
    Assert.AreEqual(6, bounds.Y2);
    Assert.AreEqual(7, bounds.Z2);
  }

  [TestMethod]
  public void GetFaceBounds3() {
    Cuboidf bounds = new();
    float[] xyz = new float[3 * 15];
    xyz[4 * 3 + 0] = 5;
    xyz[4 * 3 + 1] = 6;
    xyz[4 * 3 + 2] = 7;
    xyz[5 * 3 + 0] = 2;
    xyz[5 * 3 + 1] = 3;
    xyz[5 * 3 + 2] = 4;
    xyz[6 * 3 + 0] = 8;
    xyz[6 * 3 + 1] = 9;
    xyz[6 * 3 + 2] = 10;
    MeshUtil.GetFaceBounds(bounds, xyz, 4, 7);
    Assert.AreEqual(2, bounds.X1);
    Assert.AreEqual(3, bounds.Y1);
    Assert.AreEqual(4, bounds.Z1);
    Assert.AreEqual(8, bounds.X2);
    Assert.AreEqual(9, bounds.Y2);
    Assert.AreEqual(10, bounds.Z2);
  }

  [TestMethod]
  public void GetTriangleProjectionHalfHorizontal() {
    const float offsetX = 23;
    const float offsetY = 36;
    const float offsetZ = 57;
    FastVec3f input = new(5 + offsetX, 0 + offsetY, 0 + offsetZ);
    FastVec3f corner = new(0 + offsetX, 0 + offsetY, 0 + offsetZ);
    FastVec3f neighbor1 = new(10 + offsetX, 0 + offsetY, 0 + offsetZ);
    FastVec3f neighbor2 = new(0 + offsetX, 10 + offsetY, 0 + offsetZ);
    MeshUtil.GetTriangleProjection(EnumAxis.Z, input, corner, neighbor1,
                                   neighbor2, out float t, out float u);
    Assert.AreEqual(0.5, t, 0.001);
    Assert.AreEqual(0, u, 0.001);
  }

  [TestMethod]
  public void GetTriangleProjectionDiagonal1() {
    const float offsetX = 23;
    const float offsetY = 36;
    const float offsetZ = 57;
    FastVec3f input = new(5 + offsetX, 5 + offsetY, 0 + offsetZ);
    FastVec3f corner = new(0 + offsetX, 0 + offsetY, 0 + offsetZ);
    FastVec3f neighbor1 = new(10 + offsetX, 10 + offsetY, 0 + offsetZ);
    FastVec3f neighbor2 = new(0 + offsetX, 10 + offsetY, 0 + offsetZ);
    MeshUtil.GetTriangleProjection(EnumAxis.Z, input, corner, neighbor1,
                                   neighbor2, out float t, out float u);
    Assert.AreEqual(5 + offsetX,
                    corner.X + t * (neighbor1.X - corner.X) +
                        u * (neighbor2.X - corner.X),
                    0.001);
    Assert.AreEqual(5 + offsetY,
                    corner.Y + t * (neighbor1.Y - corner.Y) +
                        u * (neighbor2.Y - corner.Y),
                    0.001);
  }

  [TestMethod]
  public void GetTriangleProjectionDiagonal2() {
    const float offsetX = 23;
    const float offsetY = 36;
    const float offsetZ = 57;
    FastVec3f input = new(5 + offsetX, 5 + offsetY, 0 + offsetZ);
    FastVec3f corner = new(0 + offsetX, 0 + offsetY, 0 + offsetZ);
    FastVec3f neighbor1 = new(0 + offsetX, 10 + offsetY, 0 + offsetZ);
    FastVec3f neighbor2 = new(10 + offsetX, 10 + offsetY, 0 + offsetZ);
    MeshUtil.GetTriangleProjection(EnumAxis.Z, input, corner, neighbor1,
                                   neighbor2, out float t, out float u);
    Assert.AreEqual(0, t, 0.001);
    Assert.AreEqual(0.5, u, 0.001);
    Assert.AreEqual(5 + offsetX,
                    corner.X + t * (neighbor1.X - corner.X) +
                        u * (neighbor2.X - corner.X),
                    0.001);
    Assert.AreEqual(5 + offsetY,
                    corner.Y + t * (neighbor1.Y - corner.Y) +
                        u * (neighbor2.Y - corner.Y),
                    0.001);
  }

  static public MeshData MakeUpFaceMesh() {
    MeshData mesh = new(4, 6, false, true, true, true) { VerticesPerFace = 4,
                                                         IndicesPerFace = 6 };
    int[] vertexFlags = [
      BlockFacing.UP.NormalPackedFlags, BlockFacing.UP.NormalPackedFlags,
      BlockFacing.UP.NormalPackedFlags, BlockFacing.UP.NormalPackedFlags
    ];
    ModelCubeUtilExt.AddFace(mesh, BlockFacing.UP, BlockFacing.UP.PlaneCenter,
                             Vec3f.One, Vec2f.Zero, new Vec2f(1, 1), 0, 0,
                             ModelCubeUtilExt.EnumShadeMode.On, vertexFlags);
    return mesh;
  }

  [TestMethod]
  public void CopyFaceWithHoleAllHole() {
    MeshData mesh = MakeUpFaceMesh();
    Cuboidf bounds = new(0, 0, 0, 1, 1, 1);
    int hole = MeshUtil.CopyFaceWithHole(mesh, BlockFacing.UP.Axis, 0,
                                         BlockFacing.UP, bounds);
    Assert.AreEqual(4, mesh.VerticesCount);
  }

  [TestMethod]
  public void CopyFaceWithHoleBottomHalf() {
    MeshData mesh = MakeUpFaceMesh();
    Cuboidf bounds = new(0, 0, 0, 1.1f, 1f, 0.5f);
    int hole = MeshUtil.CopyFaceWithHole(mesh, BlockFacing.UP.Axis, 0,
                                         BlockFacing.UP, bounds);
    Assert.AreEqual(8, mesh.VerticesCount);
    for (int i = 0; i < 4; ++i) {
      bounds.ContainsOrTouches(mesh.xyz[i * 3 + 0], mesh.xyz[i * 3 + 1],
                               mesh.xyz[i * 3 + 2]);
    }
    Assert.AreEqual(1, hole);
  }

  [TestMethod]
  public void AddFaceHoleUp() {
    MeshData mesh = MakeUpFaceMesh();
    MeshUtil.AddFaceHole(mesh, BlockFacing.UP.Axis, 0, BlockFacing.UP);
    Assert.AreEqual(4 * 4, mesh.VerticesCount);
  }
}
