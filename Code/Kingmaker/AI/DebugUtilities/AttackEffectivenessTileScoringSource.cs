using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Kingmaker.AI.AreaScanning;
using Kingmaker.AI.AreaScanning.TileScorers;
using Kingmaker.Pathfinding;
using Kingmaker.UnitLogic.Parts;

namespace Kingmaker.AI.DebugUtilities;

public class AttackEffectivenessTileScoringSource : ITileScoringSource
{
	private const string WeightFormat = "0.###";

	public IEnumerable<CustomGridNodeBase> ScoredTiles(TileScorer scorer)
	{
		return ((AttackEffectivenessTileScorer)scorer).ScoredTiles.Keys;
	}

	public string DescribeTile(TileScorer scorer, DecisionContext context, CustomGridNodeBase node)
	{
		AttackEffectivenessTileScorer attackEffectivenessTileScorer = (AttackEffectivenessTileScorer)scorer;
		if (!attackEffectivenessTileScorer.ScoredTiles.TryGetValue(node, out var value) || value.Count == 0)
		{
			return "targets = 0";
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("targets = ").Append(value.Count).Append(": ");
		for (int i = 0; i < value.Count; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(", ");
			}
			AffectedTarget target = value[i];
			PartHealth healthOptional = target.Entity.GetHealthOptional();
			stringBuilder.Append(AILogTileScoring.DescribeEntity(target.Entity)).Append("(HP left ").Append((healthOptional != null) ? healthOptional.HitPointsLeft.ToString() : "?")
				.Append(", damage percent ")
				.Append(target.DamagePercent)
				.Append("%, target weight = ")
				.Append(attackEffectivenessTileScorer.GetTargetWeight(context, target).ToString("0.###", CultureInfo.InvariantCulture))
				.Append(')');
		}
		return stringBuilder.ToString();
	}
}
