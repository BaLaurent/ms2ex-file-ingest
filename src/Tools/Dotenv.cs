using System;
using IOFile = System.IO.File;

namespace Maple2.Tools;

public static class DotEnv {
    public static void Load() {
        string dotenv = Path.Combine(Paths.SOLUTION_DIR, ".env");

        // the file is optional: container runs get their settings from the
        // compose environment and must not have them overridden below
        if (!IOFile.Exists(dotenv)) {
            return;
        }

        foreach (string line in IOFile.ReadAllLines(dotenv)) {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) {
                continue;
            }

            int index = line.IndexOf('=');
            if (index == -1) {
                Console.WriteLine($"Invalid .env line: {line}");
                continue;
            }

            string key = line[..index].Trim();
            if (Environment.GetEnvironmentVariable(key) != null) {
                continue;
            }

            string value = line[(index + 1)..].Trim();

            Environment.SetEnvironmentVariable(key, value);
        }
    }
}
