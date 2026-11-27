using System;
using System.Threading;
using System.Threading.Tasks;

namespace Kingmaker.Networking;

internal static class SteamSaveTransferBatchScheduler
{
	internal static Task<TResult[]> Run<TResult>(int targetsCount, bool parallel, Func<int, CancellationToken, Task<TResult>> send, CancellationToken cancellationToken)
	{
		if (targetsCount < 0)
		{
			throw new ArgumentOutOfRangeException("targetsCount");
		}
		if (send == null)
		{
			throw new ArgumentNullException("send");
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (!parallel)
		{
			return RunSequential(targetsCount, send, cancellationToken);
		}
		return RunParallel(targetsCount, send, cancellationToken);
	}

	private static async Task<TResult[]> RunParallel<TResult>(int targetsCount, Func<int, CancellationToken, Task<TResult>> send, CancellationToken cancellationToken)
	{
		using CancellationTokenSource batchCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		Task<TResult>[] array = new Task<TResult>[targetsCount];
		for (int i = 0; i < targetsCount; i++)
		{
			array[i] = (batchCancellation.IsCancellationRequested ? Task.FromCanceled<TResult>(batchCancellation.Token) : RunParallelTarget(i, send, batchCancellation));
		}
		return await Task.WhenAll(array);
	}

	private static async Task<TResult> RunParallelTarget<TResult>(int targetIndex, Func<int, CancellationToken, Task<TResult>> send, CancellationTokenSource batchCancellation)
	{
		try
		{
			return await send(targetIndex, batchCancellation.Token);
		}
		catch (OperationCanceledException) when (batchCancellation.IsCancellationRequested)
		{
			throw;
		}
		catch
		{
			batchCancellation.Cancel();
			throw;
		}
	}

	private static async Task<TResult[]> RunSequential<TResult>(int targetsCount, Func<int, CancellationToken, Task<TResult>> send, CancellationToken cancellationToken)
	{
		TResult[] results = new TResult[targetsCount];
		for (int i = 0; i < targetsCount; i++)
		{
			cancellationToken.ThrowIfCancellationRequested();
			TResult[] array = results;
			int num = i;
			array[num] = await send(i, cancellationToken);
		}
		return results;
	}
}
