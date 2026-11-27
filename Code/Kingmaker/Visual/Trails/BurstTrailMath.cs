using Unity.Collections;
using Unity.Mathematics;

namespace Kingmaker.Visual.Trails;

public static class BurstTrailMath
{
	public static float EvaluateOffsetEntry(in OffsetEntryData entry, in OffsetEntryData offsets, float time, float scrollTime)
	{
		return math.sin((entry.OffsetX + offsets.OffsetX + time + scrollTime * (entry.ScrollSpeed + offsets.ScrollSpeed)) * (entry.Frequency + offsets.Frequency)) * 0.5f * (entry.Amplitude + offsets.Amplitude) + entry.OffsetY + offsets.OffsetY;
	}

	public static float EvaluateCompositeWithOffsets(NativeArray<OffsetEntryData> entries, int start, int count, in OffsetEntryData offsets, float time, float scrollTime, in TrailCurveLut scaleLut)
	{
		time = math.saturate(time);
		float num = 0f;
		for (int i = 0; i < count; i++)
		{
			float num2 = num;
			OffsetEntryData entry = entries[start + i];
			num = num2 + EvaluateOffsetEntry(in entry, in offsets, time, scrollTime);
		}
		return num * scaleLut.Sample(time);
	}
}
