namespace Kingmaker.Visual.Trails;

public struct OffsetEntryData
{
	public float Amplitude;

	public float Frequency;

	public float OffsetX;

	public float OffsetY;

	public float ScrollSpeed;

	public static OffsetEntryData From(CompositeAnimationCurve.Entry entry)
	{
		OffsetEntryData result = default(OffsetEntryData);
		result.Amplitude = entry.Amplitude;
		result.Frequency = entry.Frequency;
		result.OffsetX = entry.OffsetX;
		result.OffsetY = entry.OffsetY;
		result.ScrollSpeed = entry.ScrollSpeed;
		return result;
	}
}
