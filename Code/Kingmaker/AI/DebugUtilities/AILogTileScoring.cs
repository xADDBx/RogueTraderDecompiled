using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Kingmaker.AI.AreaScanning;
using Kingmaker.AI.AreaScanning.Scoring;
using Kingmaker.AI.AreaScanning.TileScorers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Pathfinding;
using Pathfinding;

namespace Kingmaker.AI.DebugUtilities;

public class AILogTileScoring : AILogObject
{
	private struct Row
	{
		public CustomGridNodeBase Node;

		public ScoreSet Scores;
	}

	private const int MaxRows = 25;

	private const string ScoreFormat = "G9";

	private const string MpFormat = "0.##";

	private static readonly Dictionary<Type, ITileScoringSource> Sources = new Dictionary<Type, ITileScoringSource> { 
	{
		typeof(AttackEffectivenessTileScorer),
		new AttackEffectivenessTileScoringSource()
	} };

	private readonly string _message;

	public AILogTileScoring(TileScorer scorer, DecisionContext context, ScoreOrder scoreOrder, int candidateCount, GraphNode currentNode, GraphNode pickedNode)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("TileScoring by ").Append(scorer.GetType().Name).Append(" for ")
			.Append(DescribeEntity(context.Unit))
			.Append(", ability: ")
			.AppendLine(context.AbilityInfo?.ability?.Blueprint?.name ?? "<null>");
		stringBuilder.Append("  score order: ").AppendLine(FormatScoreOrder(scoreOrder));
		stringBuilder.Append("  current tile: ").Append(DescribeNode(currentNode)).Append(", picked tile: ")
			.AppendLine(DescribeNode(pickedNode));
		AppendTiles(stringBuilder, scorer, context, scoreOrder, candidateCount, currentNode, pickedNode);
		_message = stringBuilder.ToString();
	}

	public override string GetLogString()
	{
		return _message;
	}

	public static string DescribeEntity(MechanicEntity entity)
	{
		if (entity == null)
		{
			return "<null>";
		}
		if (!string.IsNullOrEmpty(entity.Name))
		{
			return entity.Name;
		}
		return entity.Blueprint.name;
	}

	private static void AppendTiles(StringBuilder sb, TileScorer scorer, DecisionContext context, ScoreOrder scoreOrder, int candidateCount, GraphNode currentNode, GraphNode pickedNode)
	{
		if (!Sources.TryGetValue(scorer.GetType(), out var value))
		{
			sb.Append("  <").Append(scorer.GetType().Name).AppendLine(" keeps no per-tile data>");
			return;
		}
		List<ScoreType> list = CollectActiveScores(scoreOrder);
		List<Row> list2 = new List<Row>();
		foreach (CustomGridNodeBase item in value.ScoredTiles(scorer))
		{
			ScoreSet scores = default(ScoreSet);
			foreach (ScoreType item2 in list)
			{
				scores.Set(item2, scorer.CalculateTileScore(context, item, item2));
			}
			list2.Add(new Row
			{
				Node = item,
				Scores = scores
			});
		}
		list2.Sort((Row a, Row b) => scoreOrder.Compare(b.Scores, a.Scores));
		sb.Append("  scored ").Append(list2.Count).Append(" of ")
			.Append(candidateCount)
			.AppendLine(" candidate tiles (the rest were dropped before scoring)");
		int num = 0;
		bool flag = false;
		for (int i = 0; i < list2.Count; i++)
		{
			bool flag2 = list2[i].Node == currentNode;
			if (num < 25 || flag2)
			{
				AppendRow(sb, value, scorer, context, list2[i], list, i + 1, flag2, list2[i].Node == pickedNode);
				num++;
				flag = flag || flag2;
			}
		}
		if (list2.Count > num)
		{
			sb.Append("  ... ").Append(list2.Count - num).AppendLine(" more tiles omitted");
		}
		if (!flag)
		{
			sb.AppendLine("  The tile the unit stands on was NOT among the scored ones - it never had a chance to win");
		}
	}

	private static void AppendRow(StringBuilder sb, ITileScoringSource source, TileScorer scorer, DecisionContext context, Row row, List<ScoreType> activeScores, int rank, bool isCurrent, bool isPicked)
	{
		sb.Append("  #").Append(rank).Append(' ')
			.Append(DescribeNode(row.Node));
		if (!context.UnitMoveVariants.IsZero && context.UnitMoveVariants.cells.TryGetValue(row.Node, out var value))
		{
			StringBuilder stringBuilder = sb.Append(" mp_cost = ");
			float length = value.Length;
			stringBuilder.Append(length.ToString("0.##", CultureInfo.InvariantCulture));
		}
		foreach (ScoreType activeScore in activeScores)
		{
			sb.Append(" | ").Append(activeScore).Append(" = ")
				.Append(FormatScore(row.Scores.Get(activeScore)));
		}
		string value2 = source.DescribeTile(scorer, context, row.Node);
		if (!string.IsNullOrEmpty(value2))
		{
			sb.Append(" | ").Append(value2);
		}
		if (isPicked)
		{
			sb.Append("  <= PICKED");
		}
		if (isCurrent)
		{
			sb.Append("  <= CURRENT");
		}
		sb.AppendLine();
	}

	private static List<ScoreType> CollectActiveScores(ScoreOrder scoreOrder)
	{
		List<ScoreType> list = new List<ScoreType>();
		foreach (ScorePair item in scoreOrder)
		{
			if (item.factor != ScoreFactor.Ignored)
			{
				list.Add(item.type);
			}
		}
		return list;
	}

	private static string FormatScoreOrder(ScoreOrder scoreOrder)
	{
		StringBuilder stringBuilder = new StringBuilder();
		StringBuilder stringBuilder2 = new StringBuilder();
		foreach (ScorePair item in scoreOrder)
		{
			StringBuilder stringBuilder3 = ((item.factor == ScoreFactor.Ignored) ? stringBuilder2 : stringBuilder);
			if (stringBuilder3.Length > 0)
			{
				stringBuilder3.Append(", ");
			}
			stringBuilder3.Append(item.type);
			if (item.factor == ScoreFactor.Inverted)
			{
				stringBuilder3.Append("(Inverted)");
			}
		}
		return string.Format("active [{0}], ignored [{1}]", (stringBuilder.Length > 0) ? stringBuilder.ToString() : "none", stringBuilder2);
	}

	private static string FormatScore(Score score)
	{
		if (score.IsZero)
		{
			return "0";
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < score.values.Length; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append('/');
			}
			stringBuilder.Append(score.values[i].ToString("G9", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}

	private static string DescribeNode(GraphNode node)
	{
		if (!(node is CustomGridNodeBase customGridNodeBase))
		{
			return "<null>";
		}
		return $"({customGridNodeBase.XCoordinateInGrid}, {customGridNodeBase.ZCoordinateInGrid})";
	}
}
