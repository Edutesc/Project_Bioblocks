#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEngine;

/// <summary>
/// Aligns the minimum iOS version of CocoaPods dependencies with the app.
/// </summary>
public static class iOSDeploymentTargetPostProcess
{
    private const string BeginMarker = "# BEGIN BIOBLOCKS iOS deployment target";
    private const string EndMarker = "# END BIOBLOCKS iOS deployment target";

    // EDM4U generates the Podfile at order 40 and runs pod install at order 50.
    // Insert our hook between those callbacks, so no second pod install is needed.
    [PostProcessBuild(45)]
    public static void OnPostprocessBuild(BuildTarget target, string buildPath)
    {
        if (target != BuildTarget.iOS)
            return;

        string path = Path.Combine(buildPath, "Podfile");
        try
        {
            string deploymentTarget = PlayerSettings.iOS.targetOSVersionString;
            if (!File.Exists(path))
                throw new FileNotFoundException("Podfile não encontrado. Verifique o iOS Resolver do EDM4U.", path);

            string original = File.ReadAllText(path);
            string updated = UpdatePodfile(original, deploymentTarget);
            if (updated != original)
                File.WriteAllText(path, updated, new UTF8Encoding(false));

            Debug.Log($"[BioBlocks iOS] Deployment Target mínimo dos Pods: {deploymentTarget}. " +
                      "A configuração será aplicada pelo pod install do EDM4U.");
        }
        catch (Exception exception)
        {
            throw new BuildFailedException("[BioBlocks iOS] Não foi possível configurar o Deployment Target dos Pods: " +
                                           exception.Message);
        }
    }

    // Kept separate from the build callback to allow testing on Podfile contents.
    internal static string UpdatePodfile(string original, string deploymentTarget)
    {
        if (!Regex.IsMatch(deploymentTarget ?? string.Empty, @"\A\d+\.\d+(?:\.\d+)?\z"))
            throw new ArgumentException("Versão mínima do iOS inválida: " + deploymentTarget);

        string newline = original.Contains("\r\n") ? "\r\n" : "\n";
        var managedBlock = new Regex("(?m)^" + Regex.Escape(BeginMarker) + @"\r?\n[\s\S]*?^" +
                                     Regex.Escape(EndMarker) + @"\r?$(?:\n)?");
        var matches = managedBlock.Matches(original);
        if (matches.Count > 1 || (matches.Count == 0 &&
            (original.Contains(BeginMarker) || original.Contains(EndMarker))))
            throw new InvalidOperationException("Bloco BioBlocks duplicado ou incompleto no Podfile.");

        string basePodfile = managedBlock.Replace(original, string.Empty);

        // CocoaPods permits a single post_install hook. Never replace another
        // plugin's hook silently: report the conflict instead of losing its logic.
        if (Regex.IsMatch(basePodfile, @"(?m)^\s*post_install\b"))
            throw new InvalidOperationException("Já existe outro hook post_install no Podfile. " +
                                                "Integre as duas configurações antes de exportar.");

        string block = string.Join(newline, new[]
        {
            BeginMarker,
            "post_install do |installer|",
            $"  minimum = Gem::Version.new('{deploymentTarget}')",
            "  installer.pods_project.targets.each do |target|",
            "    target.build_configurations.each do |config|",
            "      current = config.build_settings['IPHONEOS_DEPLOYMENT_TARGET']",
            "      if current.nil? || current.to_s.empty? || current == '$(inherited)' || Gem::Version.new(current.to_s) < minimum",
            "        config.build_settings['IPHONEOS_DEPLOYMENT_TARGET'] = minimum.to_s",
            "      end",
            "    end",
            "  end",
            "end",
            EndMarker
        });

        return basePodfile.TrimEnd('\r', '\n') + newline + newline + block + newline;
    }
}
#endif
