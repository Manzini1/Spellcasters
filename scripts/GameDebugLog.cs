using System;
using System.IO;
using Godot;

namespace Spellcasters;

public static class GameDebugLog
{
	private const string UserLogPath = "user://spellcasters_marker_debug.log";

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
		GD.Print($"[DBG] {line}");

		try
		{
			File.AppendAllText(LogPath, line + System.Environment.NewLine);
		}
		catch (Exception ex)
		{
			GD.PushWarning($"Could not write debug log: {ex.Message}");
		}
	}
}
