using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using BioBlocks.Content;
using System.Threading.Tasks;
using Firebase.Firestore;
using UnityEngine;
using QuestionSystem;

public class FirestoreQuestionRepository : MonoBehaviour, IFirestoreQuestionRepository
{
    private FirebaseFirestore db;
    private bool isInitialized;

    private const string COLLECTION      = "Questions";
    private const string CONFIG_COLLECTION = "Config";
    private const string STATS_DOCUMENT    = "QuestionStats";

    // ── Inicialização ──────────────────────────────────────────────────────────

    public void Initialize()
    {
        if (isInitialized) return;

        try
        {
            db = FirebaseFirestore.DefaultInstance;
            isInitialized = true;
            Debug.Log("[FirestoreQuestionRepository] Inicializado com sucesso.");
        }
        catch (Exception e)
        {
            Debug.LogError($"[FirestoreQuestionRepository] Falha na inicialização: {e.Message}");
            throw;
        }
    }

    // ── Leitura ────────────────────────────────────────────────────────────────

    public async Task<HashSet<string>> GetChangedIds(long fromExclusive, long toInclusive)
    {
        EnsureInitialized();
        QuerySnapshot snapshot;
        try
        {
            snapshot = await db.Collection("QuestionChanges")
                .WhereGreaterThan("version", fromExclusive)
                .WhereLessThanOrEqualTo("version", toInclusive)
                .OrderBy("version").GetSnapshotAsync(Source.Server);
        }
        catch (FirestoreException ex) when (ex.ErrorCode == FirestoreError.PermissionDenied)
        {
            // Ambientes com regras antigas ainda permitem ler Questions.
            Debug.LogWarning("[FirestoreQuestionRepository] Leitura de QuestionChanges negada. Tentando download completo de Questions.");
            return null;
        }

        long expected = fromExclusive;
        var ids = new HashSet<string>();
        foreach (var doc in snapshot.Documents)
        {
            if (!doc.TryGetValue<long>("version", out var version) || version != ++expected ||
                !doc.TryGetValue<string>("questionId", out var id) || string.IsNullOrWhiteSpace(id) ||
                (doc.TryGetValue<bool>("requiresFullSync", out var full) && full))
                return null;
            ids.Add(id);
        }
        return expected == toInclusive ? ids : null;
    }

    public async Task<List<Question>> GetQuestionsByIds(HashSet<string> ids)
    {
        EnsureInitialized();
        // Releia o estado atual: eventos de exclusão e recriação podem chegar fora de ordem.
        var keys = new List<string>(ids);
        var questions = new List<Question>();
        const int batchSize = 10;
        for (int i = 0; i < keys.Count; i += batchSize)
        {
            var batch = keys.GetRange(i, Math.Min(batchSize, keys.Count - i));
            var snapshot = await db.Collection(COLLECTION)
                .WhereIn(FieldPath.DocumentId, batch).GetSnapshotAsync(Source.Server);
            foreach (var doc in snapshot.Documents)
            {
                var question = ConvertFromFirestore(doc);
                if (question == null || question.globalId != doc.Id)
                    throw new InvalidOperationException($"Questão inválida: {doc.Id}");
                questions.Add(question);
            }
        }
        return questions;
    }

    public async Task<List<Question>> GetAllQuestions()
    {
        EnsureInitialized();

        try
        {
            Debug.Log("[FirestoreQuestionRepository] Baixando todas as questões do Firestore...");

            QuerySnapshot snapshot = await db.Collection(COLLECTION).GetSnapshotAsync(Source.Server);
            var questions = new List<Question>(snapshot.Count);

            foreach (DocumentSnapshot doc in snapshot.Documents)
            {
                if (!doc.Exists) continue;

                Question q = ConvertFromFirestore(doc);
                if (q == null) throw new InvalidOperationException($"Questão inválida: {doc.Id}");
                questions.Add(q);
            }

            Debug.Log($"[FirestoreQuestionRepository] {questions.Count} questões carregadas do Firestore.");
            return questions;
        }
        catch (Exception e)
        {
            Debug.LogError($"[FirestoreQuestionRepository] Erro em GetAllQuestions: {e.Message}");
            throw;
        }
    }

    public async Task<List<Question>> GetQuestionsByDatabankName(string databankName)
    {
        EnsureInitialized();

        try
        {
            Debug.Log($"[FirestoreQuestionRepository] Baixando questões do banco '{databankName}'...");

            Query query = db.Collection(COLLECTION)
                            .WhereEqualTo("questionDatabankName", databankName);

            QuerySnapshot snapshot = await query.GetSnapshotAsync();
            var questions = new List<Question>(snapshot.Count);

            foreach (DocumentSnapshot doc in snapshot.Documents)
            {
                if (!doc.Exists) continue;

                Question q = ConvertFromFirestore(doc);
                if (q != null)
                    questions.Add(q);
            }

            Debug.Log($"[FirestoreQuestionRepository] {questions.Count} questões carregadas para '{databankName}'.");
            return questions;
        }
        catch (Exception e)
        {
            Debug.LogError($"[FirestoreQuestionRepository] Erro em GetQuestionsByDatabankName('{databankName}'): {e.Message}");
            throw;
        }
    }

    public async Task<long> GetRemoteVersion()
    {
        EnsureInitialized();

        try
        {
            DocumentSnapshot doc = await db
                .Collection(CONFIG_COLLECTION)
                .Document(STATS_DOCUMENT)
                .GetSnapshotAsync(Source.Server);

            if (!doc.Exists)
            {
                Debug.LogWarning("[FirestoreQuestionRepository] Config/QuestionStats não encontrado — retornando -1.");
                return -1L;
            }

            var data = doc.ToDictionary();
            if (data.TryGetValue("Version", out object val))
            {
                if (val is long   l) return l;
                if (val is int    i) return (long)i;
                if (long.TryParse(val.ToString(), out long parsed)) return parsed;
            }

            Debug.LogWarning("[FirestoreQuestionRepository] Campo 'Version' não encontrado em QuestionStats — retornando -1.");
            return -1L;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[FirestoreQuestionRepository] Erro ao ler versão remota: {e.Message}");
            return -1L;
        }
    }

    // ── Conversão Firestore → Question ─────────────────────────────────────────

    private Question ConvertFromFirestore(DocumentSnapshot doc)
    {
        try
        {
            var data = doc.ToDictionary();

            var question = new Question
            {
                globalId              = GetString(data, "globalId",              doc.Id),
                questionDatabankName  = GetString(data, "questionDatabankName",  ""),
                questionText          = GetString(data, "questionText",           ""),
                correctIndex          = GetInt   (data, "correctIndex",           0),
                questionNumber        = GetInt   (data, "questionNumber",         0),
                answerType            = GetAnswerType(data),
                questionType          = GetQuestionType(data),
                questionImagePath     = GetString(data, "questionImagePath",      ""),
                questionLevel         = GetInt   (data, "questionLevel",          1),
                questionInDevelopment = GetBool  (data, "questionInDevelopment",  false),
                topic                 = GetString(data, "topic",                  ""),
                displayName           = GetString(data, "displayName",            ""),
                subtopic              = GetString(data, "subtopic",               null),
                bloomLevel            = GetBloomLevel(data, "bloomLevel"),
                conceptTags           = GetStringList(data, "conceptTags"),
                prerequisites         = GetStringList(data, "prerequisites"),
                answers               = GetStringArray(data, "answers"),
                questionHint          = GetHint(data, "questionHint")
            };

            if (TryReadQuestionContent(data, out var content, out var contentError))
                question.questionContent = content;
            else
                Debug.LogWarning($"[FirestoreQuestionRepository] Conteúdo estruturado inválido em '{doc.Id}': {contentError}. Usando enunciado legado.");

            return question;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[FirestoreQuestionRepository] Erro ao converter documento '{doc.Id}': {e.Message}");
            return null;
        }
    }

    // O campo estruturado é opcional e fica independente dos campos legados.
    // Firestore retorna inteiros como long e números fracionários como double.
    public static bool TryReadQuestionContent(IDictionary<string, object> data,
        out ContentDocument content, out string error)
    {
        content = null;
        error = null;
        if (!data.TryGetValue("questionContent", out object raw) || raw == null)
            return true;

        if (!(raw is IDictionary<string, object> map) ||
            !map.TryGetValue("schemaVersion", out var version) ||
            !TryInteger(version, out int schemaVersion) ||
            !map.TryGetValue("blocks", out var blocks) || !(blocks is IList list))
        {
            error = "Formato de documento inválido.";
            return false;
        }

        var candidate = new ContentDocument { schemaVersion = schemaVersion };
        foreach (var item in list)
        {
            if (!(item is IDictionary<string, object> blockMap) ||
                !TryReadBlock(blockMap, out var block))
            {
                error = "Formato de bloco inválido.";
                return false;
            }
            candidate.blocks.Add(block);
        }
        if (!ContentDocumentValidator.TryValidate(candidate, out error)) return false;
        content = candidate;
        return true;
    }

    private static bool TryReadBlock(IDictionary<string, object> map, out ContentBlock block)
    {
        block = null;
        if (!map.TryGetValue("type", out var rawType)) return false;
        ContentBlockType type;
        if (rawType is string name)
        {
            if (!Enum.TryParse(name, true, out type)) return false;
        }
        else
        {
            if (!TryInteger(rawType, out var value)) return false;
            type = (ContentBlockType)value;
        }

        var candidate = new ContentBlock
        {
            type = type,
            blockId = ReadBlockString(map, "blockId"),
            text = ReadBlockString(map, "text"),
            imagePath = ReadBlockString(map, "imagePath"),
            caption = ReadBlockString(map, "caption"),
            alternativeText = ReadBlockString(map, "alternativeText")
        };
        if (map.TryGetValue("widthPercent", out var width))
        {
            if (!TryNumber(width, out var number) || number < 0 || number > 100) return false;
            candidate.widthPercent = (float)number;
        }
        if (map.TryGetValue("headingLevel", out var heading))
        {
            if (!TryInteger(heading, out int level)) return false;
            candidate.headingLevel = level;
        }
        block = candidate;
        return true;
    }

    private static string ReadBlockString(IDictionary<string, object> map, string key) =>
        map.TryGetValue(key, out var value) ? value as string : null;

    private static bool TryNumber(object value, out double number)
    {
        number = 0;
        if (!(value is int || value is long || value is float || value is double)) return false;
        number = Convert.ToDouble(value, CultureInfo.InvariantCulture);
        return !double.IsNaN(number) && !double.IsInfinity(number);
    }

    private static bool TryInteger(object value, out int number)
    {
        number = 0;
        if (!TryNumber(value, out var raw) || raw < int.MinValue || raw > int.MaxValue ||
            raw != Math.Truncate(raw)) return false;
        number = (int)raw;
        return true;
    }

    // ── Helpers de extração de tipos ───────────────────────────────────────────

    private static string GetString(Dictionary<string, object> data, string key, string defaultValue)
    {
        if (data.TryGetValue(key, out object value) && value != null)
            return value.ToString();
        return defaultValue;
    }

    private static int GetInt(Dictionary<string, object> data, string key, int defaultValue)
    {
        if (data.TryGetValue(key, out object value) && value != null)
        {
            if (value is long l)   return (int)l;
            if (value is int  i)   return i;
            if (int.TryParse(value.ToString(), out int parsed)) return parsed;
        }
        return defaultValue;
    }

    private static bool GetBool(Dictionary<string, object> data, string key, bool defaultValue)
    {
        if (data.TryGetValue(key, out object value) && value != null)
        {
            if (value is bool b) return b;
            if (bool.TryParse(value.ToString(), out bool parsed)) return parsed;
        }
        return defaultValue;
    }

    private static BloomLevel GetBloomLevel(Dictionary<string, object> data, string key)
    {
        string raw = GetString(data, key, "");
        if (!string.IsNullOrEmpty(raw) &&
            System.Enum.TryParse(raw, ignoreCase: true, out BloomLevel result))
            return result;
        return BloomLevel.Unclassified;
    }

    /// <summary>
    /// Lê questionType do Firestore com retrocompatibilidade:
    ///   - Novo formato: campo "questionType" como string ("text" / "image")
    ///   - Formato legado: campo "isImageQuestion" como bool
    /// </summary>
    private static QuestionType GetQuestionType(Dictionary<string, object> data)
    {
        if (data.TryGetValue("questionType", out object newVal) && newVal != null)
        {
            if (System.Enum.TryParse(newVal.ToString(), ignoreCase: true, out QuestionType parsed))
                return parsed;
        }
        return GetBool(data, "isImageQuestion", false) ? QuestionType.Image : QuestionType.Text;
    }

    /// <summary>
    /// Lê answerType do Firestore com retrocompatibilidade:
    ///   - Novo formato: campo "answerType" como string ("text" / "image")
    ///   - Formato legado: campo "isImageAnswer" como bool
    /// </summary>
    private static AnswerType GetAnswerType(Dictionary<string, object> data)
    {
        if (data.TryGetValue("answerType", out object newVal) && newVal != null)
        {
            if (System.Enum.TryParse(newVal.ToString(), ignoreCase: true, out AnswerType parsed))
                return parsed;
        }
        return GetBool(data, "isImageAnswer", false) ? AnswerType.Image : AnswerType.Text;
    }

    private static string[] GetStringArray(Dictionary<string, object> data, string key)
    {
        if (data.TryGetValue(key, out object value) && value is List<object> list)
        {
            var result = new string[list.Count];
            for (int i = 0; i < list.Count; i++)
                result[i] = list[i]?.ToString() ?? "";
            return result;
        }

        return new string[0];
    }

    private static List<string> GetStringList(Dictionary<string, object> data, string key)
    {
        if (data.TryGetValue(key, out object value) && value is List<object> list)
        {
            var result = new List<string>(list.Count);
            foreach (var item in list)
                if (item != null) result.Add(item.ToString());
            return result;
        }
        return new List<string>();
    }

    private static QuestionHint GetHint(Dictionary<string, object> data, string key)
    {
        if (data.TryGetValue(key, out object value) && value is Dictionary<string, object> map)
        {
            return new QuestionHint
            {
                imagePath = GetString(map, "imagePath", null),
                link      = GetString(map, "link",      GetString(map, "Link", null)),
                text      = GetString(map, "text",      null),
                videoUrl  = GetString(map, "videoUrl",  null)
            };
        }
        return new QuestionHint();
    }

    // ── Utilitário ─────────────────────────────────────────────────────────────

    private void EnsureInitialized()
    {
        if (!isInitialized)
            throw new InvalidOperationException("[FirestoreQuestionRepository] Não inicializado. Chame Initialize() antes de usar.");
    }
}
