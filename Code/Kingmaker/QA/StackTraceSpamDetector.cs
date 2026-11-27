using System;
using System.Threading;
using System.Threading.Tasks;
using Core.Async;
using Core.Cheats;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.PubSubSystem.Core.Interfaces;
using Kingmaker.Utility;
using Kingmaker.Utility.BuildModeUtils;
using Kingmaker.Utility.CommandLineArgs;
using Kingmaker.Utility.DotNetExtensions;
using Owlcat.Runtime.Core.Logging;
using UnityEngine;

namespace Kingmaker.QA;

public static class StackTraceSpamDetector
{
	private class StackTraceSpamDetectorDisposableLogSink : IDisposableLogSink, ILogSink, IDisposable, IOpenLoadingScreenHandler, ISubscriber, ICloseLoadingScreenHandler, IGameModeHandler
	{
		private bool m_IsLoadingWindowOpened;

		private GameModeType m_GameMode = GameModeType.None;

		private CancellationTokenSource m_CancellationTokenSource;

		private Task m_CheckTask;

		public StackTraceSpamDetectorDisposableLogSink()
		{
			EventBus.Subscribe(this);
			m_CancellationTokenSource = new CancellationTokenSource();
			m_CheckTask = CheckTask(m_CancellationTokenSource.Token);
		}

		private async Task CheckTask(CancellationToken token)
		{
			while (!token.IsCancellationRequested)
			{
				try
				{
					DateTime now = DateTime.Now;
					Tuple<ISpamDetectionStrategy, Action<SpamDetectionResult>>[] s_DetectionStrategies = StackTraceSpamDetector.s_DetectionStrategies;
					for (int i = 0; i < s_DetectionStrategies.Length; i++)
					{
						var (spamDetectionStrategy2, action2) = s_DetectionStrategies[i];
						var (flag, spamDetectionResult) = spamDetectionStrategy2.Check(s_RegistrerService);
						if (spamDetectionResult != null)
						{
							action2(spamDetectionResult);
							s_RegistrerService.Clear();
							s_CooldownTimer = now + s_CooldownTime;
							break;
						}
						if (flag)
						{
							break;
						}
					}
				}
				catch (Exception ex)
				{
					_ = ex;
					await Task.Delay(1000, token);
				}
				await Task.Delay(100, token);
			}
		}

		public void Log(LogInfo logInfo)
		{
			try
			{
				if (!m_IsLoadingWindowOpened && !(m_GameMode == GameModeType.None))
				{
					LogCallback(logInfo);
				}
			}
			catch (Exception)
			{
			}
		}

		public void Destroy()
		{
		}

		public void Dispose()
		{
			EventBus.Unsubscribe(this);
			m_CancellationTokenSource.Cancel();
		}

		public void HandleCloseLoadingScreen()
		{
			m_IsLoadingWindowOpened = false;
			DateTime dateTime = DateTime.Now + TimeSpan.FromSeconds(5.0);
			s_CooldownTimer = ((dateTime > s_CooldownTimer) ? dateTime : s_CooldownTimer);
		}

		public void HandleOpenLoadingScreen()
		{
			m_IsLoadingWindowOpened = true;
		}

		public void OnGameModeStart(GameModeType gameMode)
		{
			m_GameMode = gameMode;
		}

		public void OnGameModeStop(GameModeType gameMode)
		{
		}
	}

	private static TimeSpan s_CooldownTime = TimeSpan.FromSeconds(30.0);

	private static DateTime s_CooldownTimer = DateTime.MinValue;

	private static bool s_SuppressStackTraceDetection;

	private static RegistrationService<LogItem> s_RegistrerService = new RegistrationService<LogItem>(300);

	private static readonly CountInTimeDetectionStrategy ExtremelyFastSpam = new CountInTimeDetectionStrategy("Extremely fast spam!", ReportingUtils.Severity.Critical, ReportingUtils.FixVersions.Current, 10, TimeSpan.FromMilliseconds(100.0));

	private static readonly LongTermSpamDetectionStrategy LongTermFastSpam = new LongTermSpamDetectionStrategy("Fast long term spam!", ReportingUtils.Severity.Major, ReportingUtils.FixVersions.Current, 40, TimeSpan.FromSeconds(1.0), 2);

	private static readonly LongTermSpamDetectionStrategy LongTermNormalSpam = new LongTermSpamDetectionStrategy("Long term spam! Put a bug on this, because there will be lags on consolas!", ReportingUtils.Severity.Normal, ReportingUtils.FixVersions.Current, 1, TimeSpan.FromSeconds(1.0), 3);

	private static readonly ShiftedCountInTimeDetectionStrategy NormalSpam = new ShiftedCountInTimeDetectionStrategy("Put a bug on this, because there will be lags on consolas!", ReportingUtils.Severity.Normal, ReportingUtils.FixVersions.After, 10, TimeSpan.FromSeconds(1.0), 1, TimeSpan.FromSeconds(1.0));

	private static Tuple<ISpamDetectionStrategy, Action<SpamDetectionResult>>[] s_DetectionStrategies = new Tuple<ISpamDetectionStrategy, Action<SpamDetectionResult>>[4]
	{
		new Tuple<ISpamDetectionStrategy, Action<SpamDetectionResult>>(ExtremelyFastSpam, MaybeShowError),
		new Tuple<ISpamDetectionStrategy, Action<SpamDetectionResult>>(LongTermFastSpam, MaybeShowError),
		new Tuple<ISpamDetectionStrategy, Action<SpamDetectionResult>>(LongTermNormalSpam, MaybeShowError),
		new Tuple<ISpamDetectionStrategy, Action<SpamDetectionResult>>(NormalSpam, MaybeShowError)
	};

	public static IDisposableLogSink LogSink { get; } = new StackTraceSpamDetectorDisposableLogSink();


	private static bool IsDetectionEnabled
	{
		get
		{
			if (!s_SuppressStackTraceDetection && UnitySyncContextHolder.IsInUnity && (!Application.isEditor || BuildModeUtility.ForceSpamDetectionInEditor) && Application.isPlaying && !BuildModeUtility.StackTraceSpamDetectionDisabled)
			{
				return BuildModeUtility.IsDevelopment;
			}
			return false;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	public static void Init()
	{
		s_SuppressStackTraceDetection = CommandLineArguments.Parse().Contains("-suppressStackTraceSpamDetection");
	}

	[Cheat(Name = "spam_stacktrace_detection", Description = "Sets the stack-trace spam-detector cooldown, in ms (frameSize/count args are validated but unused).", Category = "Debug")]
	public static void StackTraceSpamDetectionEnable(int frameSize, int count = 5, int cooldown = 30000)
	{
		if (frameSize < 0)
		{
			throw new ArgumentOutOfRangeException("frameSize", "Should be greater or equals 0");
		}
		if (count <= 0)
		{
			throw new ArgumentOutOfRangeException("count", "Should be greater than 0");
		}
		if (cooldown <= 0)
		{
			throw new ArgumentOutOfRangeException("cooldown", "Should be greater than 0");
		}
		if (s_CooldownTimer > DateTime.MinValue)
		{
			s_CooldownTimer = s_CooldownTimer - s_CooldownTime + TimeSpan.FromMilliseconds(cooldown);
		}
		s_CooldownTime = TimeSpan.FromMilliseconds(cooldown);
	}

	[Cheat(Name = "debug_spam_cooldown", Description = "Sets the spam-detector cooldown in ms; a value <=0 disables detection (infinite cooldown).", Category = "Debug")]
	public static void StackTraceSpamDetectionEnable(int cooldownMs = 30000)
	{
		if (cooldownMs <= 0)
		{
			s_CooldownTimer = DateTime.MaxValue;
			return;
		}
		s_CooldownTime = TimeSpan.FromMilliseconds(cooldownMs);
		s_CooldownTimer = s_CooldownTimer - s_CooldownTime + TimeSpan.FromMilliseconds(cooldownMs);
	}

	[Cheat(Name = "debug_spam_detection_fast", Description = "Tunes the 'extremely fast spam' detector (count within intervalMs).", Category = "Debug")]
	public static void SpamDetectionConfigFast(int count, int intervalMs)
	{
		if (count <= 0)
		{
			throw new ArgumentOutOfRangeException("count", "Should be greater than 0");
		}
		if (intervalMs <= 0)
		{
			throw new ArgumentOutOfRangeException("intervalMs", "Should be greater than 0");
		}
		ExtremelyFastSpam.Set(count, intervalMs);
	}

	[Cheat(Name = "debug_spam_detection_longterm_fast", Description = "Tunes the 'long-term fast spam' detector (count per intervalMs over N repeats).", Category = "Debug")]
	public static void SpamDetectionConfigLongTermFast(int count, int intervalMs, int times)
	{
		if (count <= 0)
		{
			throw new ArgumentOutOfRangeException("count", "Should be greater than 0");
		}
		if (intervalMs <= 0)
		{
			throw new ArgumentOutOfRangeException("intervalMs", "Should be greater than 0");
		}
		if (times < 1)
		{
			throw new ArgumentOutOfRangeException("intervalMs", "Should be greater than 0");
		}
		LongTermFastSpam.Set(count, intervalMs, times);
	}

	[Cheat(Name = "debug_spam_detection_longterm_normal", Description = "Tunes the 'long-term normal spam' detector (count per intervalMs over N repeats).", Category = "Debug")]
	public static void SpamDetectionConfigLongTermNormal(int count, int intervalMs, int times)
	{
		if (count <= 0)
		{
			throw new ArgumentOutOfRangeException("count", "Should be greater than 0");
		}
		if (intervalMs <= 0)
		{
			throw new ArgumentOutOfRangeException("intervalMs", "Should be greater than 0");
		}
		if (times < 1)
		{
			throw new ArgumentOutOfRangeException("intervalMs", "Should be greater than 0");
		}
		LongTermNormalSpam.Set(count, intervalMs, times);
	}

	[Cheat(Name = "debug_spam_detection_normal", Description = "Tunes the 'normal spam' detector (count within intervalMs).", Category = "Debug")]
	public static void SpamDetectionConfigLongTermNormal(int count, int intervalMs)
	{
		if (count <= 0)
		{
			throw new ArgumentOutOfRangeException("count", "Should be greater than 0");
		}
		if (intervalMs <= 0)
		{
			throw new ArgumentOutOfRangeException("intervalMs", "Should be greater than 0");
		}
		NormalSpam.Set(count, intervalMs);
	}

	private static void LogCallback(LogInfo logInfo)
	{
		LogSeverity severity = logInfo.Severity;
		if ((severity == LogSeverity.Error || severity == LogSeverity.Warning) && IsDetectionEnabled && logInfo.Callstack != null && !logInfo.Callstack.Empty() && !(DateTime.Now < s_CooldownTimer))
		{
			LogItem logItem = new LogItem();
			logItem.Callstack = logInfo.Callstack[0].GetFormattedMethodName();
			logItem.Message = $"[{logInfo.GetTimeStampAsString()} - {logInfo.Channel?.Name}][{logInfo.Severity:G}]: {logInfo.Message}";
			logItem.Time = logInfo.TimeStamp;
			LogItem item = logItem;
			s_RegistrerService.Register(item);
		}
	}

	private static void MaybeShowError(SpamDetectionResult result)
	{
		string message = result.Message;
		QAModeExceptionEvents.Instance.MaybeShowError($"{message}\nGameModeType:{Game.Instance.CurrentMode}\non [{DateTime.Now}]", new SpamDetectionException(Game.Instance.CurrentMode, result.Severity, result.TargetVersion, result.Items));
	}
}
