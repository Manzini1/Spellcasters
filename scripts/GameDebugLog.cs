using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Spellcasters;

public static class GameDebugLog
{
	private const string UserLogPath = "user://spellcasters_marker_debug.log";
	private static readonly bool PrintEveryLineToConsole = false;
	private static readonly ConcurrentQueue<string> PendingLines = new();
	private static int _writerScheduled;

	public static string LogPath => ProjectSettings.GlobalizePath(UserLogPath);

	public static void ResetSession()
	{
		try
		{
			var path = LogPath;
			var directory = Path.GetDirectoryName(path);
			if (!string.IsNullOrWhiteSpace(directory))
				Directory.CreateDirectory(directory);

			File.WriteAllText(path, $"=== Spellcasters debug session {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} ==={System.Environment.NewLine}");
			GD.Print($"[DBG] Log file: {path}");
		}
		catch (Exception ex)
		{
			GD.PushWarning($"Could not reset debug log: {ex.Message}");
		}
	}

	public static void Info(string area, string message)
	{
		Write("INFO", area, message);
	}

	public static void Warn(string area, string message)
	{
		Write("WARN", area, message);
	}

	public static void Checkpoint(string name, string message)
	{
		Write("CHECK", name, message);
	}

	public static string V(Vector3 value)
	{
		return $"({value.X:0.00},{value.Y:0.00},{value.Z:0.00})";
	}

	private static void Write(string level, string area, string message)
	{
		var line = $"{Time.GetTicksMsec(),8} [{level}] [{area}] {message}";
		if (PrintEveryLineToConsole)
			GD.Print($"[DBG] {line}");

		PendingLines.Enqueue(line);
		ScheduleBackgroundWrite();
	}

	private static void ScheduleBackgroundWrite()
	{
		if (Interlocked.Exchange(ref _writerScheduled, 1) != 0)
			return;

		_ = Task.Run(() =>
		{
			while (true)
			{
				var batch = new List<string>(128);
				while (batch.Count < 128 && PendingLines.TryDequeue(out var line))
					batch.Add(line);

				if (batch.Count > 0)
				{
					try
					{
						File.AppendAllLines(LogPath, batch);
					}
					catch
					{
						// Debug logging must never stall or interrupt gameplay.
					}
				}

				Interlocked.Exchange(ref _writerScheduled, 0);
				if (PendingLines.IsEmpty || Interlocked.Exchange(ref _writerScheduled, 1) != 0)
					break;
			}
		});
	}
}
