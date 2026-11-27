using UnityEngine.Rendering;

namespace Owlcat.Runtime.Visual.RenderPipeline.Lighting;

[GenerateHLSL(PackingRules.Exact, true, false, false, 1, false, false, false, -1, ".\\Library\\PackageCache\\com.owlcat.visual@2bed3c393a9f\\Runtime\\RenderPipeline\\Lighting\\LightData.cs")]
public enum GPULightType
{
	Directional,
	Spot,
	Point,
	Count
}
