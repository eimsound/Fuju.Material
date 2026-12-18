using Fuju.Animation;

namespace Fuju.Material.Tests;

/// <summary>The two motion schemes, against MotionScheme.kt's standard() and expressive().</summary>
[TestClass]
public sealed class MaterialMotionSchemeTests
{
    [TestMethod]
    public void TheStandardSchemeIsStandardMotionTokens()
    {
        MaterialMotionScheme s = MaterialMotionScheme.Standard;
        Assert.AreEqual(new Spring(700, 0.9f), s.DefaultSpatial);
        Assert.AreEqual(new Spring(1400, 0.9f), s.FastSpatial);
        Assert.AreEqual(new Spring(300, 0.9f), s.SlowSpatial);
        Assert.AreEqual(new Spring(1600, 1), s.DefaultEffects);
        Assert.AreEqual(new Spring(3800, 1), s.FastEffects);
        Assert.AreEqual(new Spring(800, 1), s.SlowEffects);
    }

    [TestMethod]
    public void TheExpressiveSchemeIsTheOneTheControlsUse()
    {
        MaterialMotionScheme s = MaterialMotionScheme.Expressive;
        Assert.AreEqual(MaterialMotion.SpatialDefault, s.DefaultSpatial);
        Assert.AreEqual(MaterialMotion.SpatialFast, s.FastSpatial);
        Assert.AreEqual(MaterialMotion.SpatialSlow, s.SlowSpatial);
        Assert.AreEqual(MaterialMotion.EffectsDefault, s.DefaultEffects);
        Assert.AreEqual(MaterialMotion.EffectsFast, s.FastEffects);
        Assert.AreEqual(MaterialMotion.EffectsSlow, s.SlowEffects);
        Assert.AreEqual(new Spring(380, 0.8f), s.DefaultSpatial);
        Assert.AreEqual(new Spring(800, 0.6f), s.FastSpatial);
        Assert.AreEqual(new Spring(200, 0.8f), s.SlowSpatial);
    }
}
