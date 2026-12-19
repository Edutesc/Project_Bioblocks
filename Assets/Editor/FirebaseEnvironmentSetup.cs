using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.Text.RegularExpressions;

/// <summary>
/// Gerencia a seleção e cópia do google-services.json correto baseado em EnvironmentConfig.FirebaseEnvironment.
/// Executa automaticamente ao entrar no editor e antes de builds.
/// </summary>
[InitializeOnLoad]
public class FirebaseEnvironmentSetup : IPreprocessBuildWithReport
{
    private const string FirebaseSourceDevPath    = "Firebase/Dev/google-services.json";
    private const string FirebaseSourceProdPath   = "Firebase/Prod/google-services.json";
    private const string FirebaseTargetPath       = "Assets/google-services.json";
    private const string FirebaseIOSSourceDevPath  = "Firebase/Dev/GoogleService-Info.plist";
    private const string FirebaseIOSSourceProdPath = "Firebase/Prod/GoogleService-Info.plist";
    private const string FirebaseIOSTargetPath     = "Assets/GoogleService-Info.plist";
    private const string FirebaseDesktopSourceDevPath  = "Firebase/Dev/google-services-desktop.json";
    private const string FirebaseDesktopSourceProdPath = "Firebase/Prod/google-services-desktop.json";
    private const string FirebaseDesktopTargetPath     = "Assets/StreamingAssets/google-services-desktop.json";

    private const string DevProjectId   = "microlearning-dev-79c0c";
    private const string ProdProjectId  = "microlearning-33132";

    public int callbackOrder => -1001; // Antes do EnvironmentSetup (-1000)

    // ── Inicialização automática no editor ──
    static FirebaseEnvironmentSetup()
    {
        EditorApplication.delayCall += () => SetupFirebaseConfiguration(isAutomatic: true);
    }

    // ── Hook de pré-build ──
    public void OnPreprocessBuild(BuildReport report)
    {
        SetupFirebaseConfiguration(isAutomatic: false);
    }

    // ── Método principal ──
    public static bool SetupFirebaseConfiguration(bool isAutomatic)
    {
        var cfg = EnvironmentConfig.Load();
        if (cfg == null)
        {
            Debug.LogError(
                "[FirebaseEnvironmentSetup] EnvironmentConfig não encontrado. " +
                "Crie via Assets > Create > BioBlocks > Environment Config.");
            return false;
        }

        string environment = cfg.FirebaseEnvironment.ToString();
        string sourceDir = Path.Combine(Application.dataPath, "..", 
            cfg.FirebaseEnvironment == FirebaseEnvironment.Prod ? FirebaseSourceProdPath : FirebaseSourceDevPath);
        string targetPath = Path.Combine(Application.dataPath, "google-services.json");
        string iosSourcePath = Path.Combine(Application.dataPath, "..",
            cfg.FirebaseEnvironment == FirebaseEnvironment.Prod ? FirebaseIOSSourceProdPath : FirebaseIOSSourceDevPath);
        string iosTargetPath = Path.Combine(Application.dataPath, "GoogleService-Info.plist");
        string desktopSourcePath = Path.Combine(Application.dataPath, "..",
            cfg.FirebaseEnvironment == FirebaseEnvironment.Prod ? FirebaseDesktopSourceProdPath : FirebaseDesktopSourceDevPath);
        string desktopTargetPath = Path.Combine(Application.dataPath, "StreamingAssets", "google-services-desktop.json");
        string expectedProjectId = cfg.FirebaseEnvironment == FirebaseEnvironment.Prod ? ProdProjectId : DevProjectId;

        try
        {
            // 1. Validar que o arquivo de origem existe
            if (!File.Exists(sourceDir))
            {
                Debug.LogError(
                    $"[FirebaseEnvironmentSetup] Arquivo não encontrado: {sourceDir}\n" +
                    $"Certifique-se de que o arquivo google-services.json está em Firebase/{environment}/");
                return false;
            }

            // 2. Copiar arquivo
            File.Copy(sourceDir, targetPath, overwrite: true);
            Debug.Log($"[FirebaseEnvironmentSetup] ✓ google-services.json copiado de Firebase/{environment}/");

            if (File.Exists(iosSourcePath))
            {
                File.Copy(iosSourcePath, iosTargetPath, overwrite: true);
                Debug.Log($"[FirebaseEnvironmentSetup] ✓ GoogleService-Info.plist copiado de Firebase/{environment}/");
            }
            else
            {
                Debug.LogWarning(
                    $"[FirebaseEnvironmentSetup] GoogleService-Info.plist não encontrado: {iosSourcePath}\n" +
                    $"Build iOS com Firebase pode falhar ou usar configuração incorreta.");
            }

            if (File.Exists(desktopSourcePath))
            {
                ValidateDesktopConfiguration(desktopSourcePath, iosSourcePath, expectedProjectId);
                Directory.CreateDirectory(Path.GetDirectoryName(desktopTargetPath));
                File.Copy(desktopSourcePath, desktopTargetPath, overwrite: true);
                Debug.Log($"[FirebaseEnvironmentSetup] ✓ google-services-desktop.json copiado de Firebase/{environment}/");
            }
            else
            {
                Debug.LogWarning(
                    $"[FirebaseEnvironmentSetup] google-services-desktop.json não encontrado: {desktopSourcePath}\n" +
                    $"Unity Editor/Device Simulator pode usar configuração Firebase incorreta.");
            }

            // 3. Validar conteúdo (verificar project_id)
            string content = File.ReadAllText(targetPath);
            if (!content.Contains(expectedProjectId))
            {
                Debug.LogWarning(
                    $"[FirebaseEnvironmentSetup] ⚠ AVISO: google-services.json copiado não contém o project_id esperado.\n" +
                    $"Esperado: {expectedProjectId}\n" +
                    $"Este arquivo pode estar desatualizado. Verifique Firebase/{environment}/google-services.json");
            }

            // 4. Marcar para reimportação
            AssetDatabase.ImportAsset("Assets/google-services.json", ImportAssetOptions.ForceUpdate);
            if (File.Exists(iosTargetPath))
                AssetDatabase.ImportAsset("Assets/GoogleService-Info.plist", ImportAssetOptions.ForceUpdate);
            if (File.Exists(desktopTargetPath))
                AssetDatabase.ImportAsset("Assets/StreamingAssets/google-services-desktop.json", ImportAssetOptions.ForceUpdate);
            Debug.Log($"[FirebaseEnvironmentSetup] ✓ Assets reimportados.");

            // 5. Log final
            if (!isAutomatic)
            {
                Debug.Log(
                    $"[FirebaseEnvironmentSetup] ▶ Pré-build configurado:\n" +
                    $"  Ambiente: {environment}\n" +
                    $"  Project ID: {expectedProjectId}\n" +
                    $"  Arquivo: {targetPath}");
            }
            else
            {
                Debug.Log(
                    $"[FirebaseEnvironmentSetup] ✓ Firebase {environment} configurado " +
                    $"({expectedProjectId})");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError(
                $"[FirebaseEnvironmentSetup] Erro ao configurar Firebase {environment}: {ex.Message}\n" +
                $"StackTrace: {ex.StackTrace}");
            return false;
        }
        return true;
    }

    // ── Menu manual para validação ──
    [MenuItem("BioBlocks/Validate Firebase Setup")]
    public static void ValidateFirebaseSetupMenu()
    {
        var cfg = EnvironmentConfig.Load();
        if (cfg == null)
        {
            EditorUtility.DisplayDialog("Erro", "EnvironmentConfig não encontrado.", "OK");
            return;
        }

        string environment = cfg.FirebaseEnvironment.ToString();
        string expectedProjectId = cfg.FirebaseEnvironment == FirebaseEnvironment.Prod ? ProdProjectId : DevProjectId;
        string targetPath = Path.Combine(Application.dataPath, "google-services.json");

        if (!File.Exists(targetPath))
        {
            EditorUtility.DisplayDialog("Erro", 
                $"google-services.json não encontrado em Assets/", "OK");
            return;
        }

        string content = File.ReadAllText(targetPath);
        bool hasCorrectProjectId = content.Contains(expectedProjectId);

        string desktopSourcePath = Path.Combine(
            Application.dataPath,
            "..",
            cfg.FirebaseEnvironment == FirebaseEnvironment.Prod
                ? FirebaseDesktopSourceProdPath
                : FirebaseDesktopSourceDevPath
        );
        string iosSourcePath = Path.Combine(
            Application.dataPath,
            "..",
            cfg.FirebaseEnvironment == FirebaseEnvironment.Prod
                ? FirebaseIOSSourceProdPath
                : FirebaseIOSSourceDevPath
        );

        bool desktopOk = true;
        string desktopError = null;
        try
        {
            ValidateDesktopConfiguration(desktopSourcePath, iosSourcePath, expectedProjectId);
        }
        catch (Exception e)
        {
            desktopOk = false;
            desktopError = e.Message;
        }

        string message = $"Ambiente: {environment}\n" +
                        $"Project ID Esperado: {expectedProjectId}\n" +
                        $"Android: {(hasCorrectProjectId ? "✓ OK" : "✗ ERRO")}\n" +
                        $"Editor/Desktop: {(desktopOk ? "✓ OK" : "✗ ERRO")}\n\n" +
                        (desktopOk ? string.Empty : $"{desktopError}\n\n") +
                        $"Se o status for ERRO, verifique Firebase/{environment}/google-services.json";

        EditorUtility.DisplayDialog("Firebase Setup Validation", message, "OK");
    }

    private static void ValidateDesktopConfiguration(
        string desktopJsonPath,
        string plistPath,
        string expectedProjectId)
    {
        if (!File.Exists(desktopJsonPath))
            throw new InvalidOperationException($"Config desktop não encontrada: {desktopJsonPath}");
        if (!File.Exists(plistPath))
            throw new InvalidOperationException($"Config iOS de referência não encontrada: {plistPath}");

        string desktop = File.ReadAllText(desktopJsonPath);
        string plist = File.ReadAllText(plistPath);

        string desktopProject = ExtractJsonString(desktop, "project_id");
        string desktopApiKey = ExtractJsonString(desktop, "current_key");
        string desktopAppId = ExtractJsonString(desktop, "mobilesdk_app_id");
        string plistProject = ExtractPlistString(plist, "PROJECT_ID");
        string plistAppId = ExtractPlistString(plist, "GOOGLE_APP_ID");

        if (desktopProject != expectedProjectId)
            throw new InvalidOperationException(
                $"Config desktop pertence a '{desktopProject}', esperado '{expectedProjectId}'."
            );

        // Desktop e iOS podem usar chaves e App IDs distintos. A chave iOS
        // pode ter restrições de aplicativo incompatíveis com o Unity Editor.
        if (string.IsNullOrWhiteSpace(desktopApiKey) || string.IsNullOrWhiteSpace(desktopAppId))
            throw new InvalidOperationException("Config desktop sem API key ou App ID.");

        string[] desktopIdParts = desktopAppId.Split(':');
        string[] iosIdParts = (plistAppId ?? string.Empty).Split(':');
        string projectNumber = ExtractJsonString(desktop, "project_number");
        if (plistProject != expectedProjectId ||
            desktopIdParts.Length < 4 || iosIdParts.Length < 4 ||
            string.IsNullOrEmpty(projectNumber) ||
            desktopIdParts[1] != projectNumber || iosIdParts[1] != projectNumber)
            throw new InvalidOperationException(
                "Config desktop e referência iOS não pertencem ao mesmo projeto Firebase."
            );
    }

    private static string ExtractJsonString(string json, string key)
    {
        Match match = Regex.Match(
            json,
            $"\\\"{Regex.Escape(key)}\\\"\\s*:\\s*\\\"([^\\\"]+)\\\""
        );
        return match.Success ? match.Groups[1].Value : null;
    }

    private static string ExtractPlistString(string plist, string key)
    {
        Match match = Regex.Match(
            plist,
            $"<key>\\s*{Regex.Escape(key)}\\s*</key>\\s*<string>([^<]+)</string>"
        );
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    [MenuItem("BioBlocks/Reset Local Data For Current Firebase Environment")]
    public static void ResetLocalDataForCurrentEnvironmentMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog(
                "Pare o Play Mode",
                "A redefinição deve ser executada fora do Play Mode para garantir que o LiteDB esteja fechado.",
                "OK"
            );
            return;
        }

        var cfg = EnvironmentConfig.Load();
        if (cfg == null)
        {
            EditorUtility.DisplayDialog("Erro", "EnvironmentConfig não encontrado.", "OK");
            return;
        }

        bool confirmed = EditorUtility.DisplayDialog(
            "Redefinir dados locais?",
            $"Isto encerrará a sessão e removerá LiteDB, cache de imagens e dados locais de usuário.\n\n" +
            $"Ambiente que permanecerá ativo: {cfg.FirebaseEnvironment}",
            "Redefinir",
            "Cancelar"
        );

        if (!confirmed)
            return;

        try
        {
            FirebaseEnvironmentGuard.ResetCurrentEnvironment(cfg.FirebaseEnvironment);
            EditorUtility.DisplayDialog(
                "Dados redefinidos",
                $"Dados locais removidos. O ambiente {cfg.FirebaseEnvironment} continua ativo.",
                "OK"
            );
        }
        catch (Exception e)
        {
            Debug.LogError($"[FirebaseEnvironmentSetup] Falha ao redefinir dados locais: {e}");
            EditorUtility.DisplayDialog("Erro", e.Message, "OK");
        }
    }
}
