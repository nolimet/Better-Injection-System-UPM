using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace BetterInjectionSystem.Editor.AgentSkills
{
    /// <summary>
    /// Copies the agent skills the package ships in <c>Skills~</c> into the project, where AI coding agents look for them:
    /// agents only load skills from the project, never from a package in <c>Library/PackageCache</c>. Each skill folder is
    /// replaced as a whole, so a new version doesn't leave stale files behind; other skills in the target folder are left
    /// alone.
    /// </summary>
    internal static class AgentSkillInstaller
    {
        private const string MenuRoot = "Window/Better Injection System/Install Agent Skills/";
        private const string SkillsFolder = "Skills~";
        private const string SkillFile = "SKILL.md";

        [MenuItem(MenuRoot + "For Claude Code")]
        private static void InstallForClaudeCode() => Install(Path.Combine(".claude", "skills"));

        [MenuItem(MenuRoot + "For Other Agents")]
        private static void InstallForOtherAgents() => Install(Path.Combine(".agents", "skills"));

        private static void Install(string targetFolder)
        {
            var source = FindSkillsFolder();
            var skills = source == null ? new List<string>() : Directory.GetDirectories(source).Where(d => File.Exists(Path.Combine(d, SkillFile))).OrderBy(d => d, StringComparer.Ordinal).ToList();
            if (skills.Count == 0)
            {
                EditorUtility.DisplayDialog("Install Agent Skills", $"No agent skills found. They are shipped in the package's {SkillsFolder} folder.", "OK");
                return;
            }

            var target = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, targetFolder);
            var names = skills.Select(Path.GetFileName).ToList();
            var replaced = names.Where(name => Directory.Exists(Path.Combine(target, name))).ToList();

            var message = $"Copy {names.Count} skills into {targetFolder}{Path.DirectorySeparatorChar} of this project?\n\n{string.Join("\n", names)}";
            if (replaced.Count > 0) message += $"\n\nThe {replaced.Count} already there are replaced, including any change made to them.";
            if (!EditorUtility.DisplayDialog("Install Agent Skills", message, "Install", "Cancel")) return;

            try
            {
                foreach (var skill in skills)
                {
                    var destination = Path.Combine(target, Path.GetFileName(skill));
                    if (Directory.Exists(destination)) Directory.Delete(destination, true);
                    CopyDirectory(skill, destination);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Install Agent Skills", $"Installing the skills into {target} failed: {ex.Message}", "OK");
                return;
            }

            Debug.Log($"Better Injection System: installed {names.Count} agent skills into {target} ({string.Join(", ", names)}). Install them again after updating the package.");
        }

        /// <summary>
        /// <c>Skills~</c> at the root of the package the library is installed from or, when the library is part of the
        /// project's assets (an export of it), in its folder, next to <c>Injector.cs</c>.
        /// </summary>
        private static string FindSkillsFolder()
        {
            var package = PackageInfo.FindForAssembly(typeof(Injector).Assembly);
            if (package != null) return Existing(Path.Combine(package.resolvedPath, SkillsFolder));

            var injectorScript = AssetDatabase.FindAssets($"{nameof(Injector)} t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(path => AssetDatabase.LoadAssetAtPath<MonoScript>(path)?.GetClass() == typeof(Injector));
            var libraryFolder = injectorScript == null ? null : Path.GetDirectoryName(Path.GetFullPath(injectorScript));
            return libraryFolder == null ? null : Existing(Path.Combine(libraryFolder, SkillsFolder));
        }

        private static string Existing(string directory) => Directory.Exists(directory) ? directory : null;

        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (var file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            foreach (var directory in Directory.GetDirectories(source)) CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
        }
    }
}
