using System.Collections.Generic;
using System.Threading.Tasks;
using QuestionSystem;

public interface IFirestoreQuestionRepository
{
    // null indica histórico incompleto ou incompatível.
    Task<HashSet<string>> GetChangedIds(long fromExclusive, long toInclusive);
    Task<List<Question>> GetQuestionsByIds(HashSet<string> ids);

    Task<List<Question>> GetAllQuestions();
    Task<List<Question>> GetQuestionsByDatabankName(string databankName);

    /// <summary>
    /// Retorna a versão atual do banco de questões armazenada em Config/QuestionStats.
    /// Retorna -1 em caso de erro (sem conexão, sem permissão, etc.) para que o
    /// chamador possa tratar como "não foi possível verificar" e não invalidar o cache.
    /// </summary>
    Task<long> GetRemoteVersion();
}