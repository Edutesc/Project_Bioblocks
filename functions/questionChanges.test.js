const {test} = require("node:test");
const assert = require("node:assert/strict");
const {syncQuestionStats} = require("./index");
const db = require("firebase-admin").firestore();

const question = {globalId: "q1", correctIndex: 0, questionDatabankName: "A"};

function deliver(before, after) {
  const snapshot = (data) => ({exists: !!data, data: () => data});
  return syncQuestionStats.run({
    id: "event1",
    params: {questionId: "q1"},
    data: {before: snapshot(before), after: snapshot(after)},
  });
}

function simulateTransaction(t, duplicate = false) {
  const writes = {};
  t.mock.method(db, "runTransaction", async (run) => run({
    get: async (ref) => ref.path === "Config/QuestionStats" ?
      {get: () => 4147} : {exists: duplicate},
    set: (ref, data) => (writes[ref.path] = data),
    create: (ref, data) => (writes[ref.path] = data),
  }));
  return writes;
}

test("correção registra a mesma versão sem alterar as contagens", async (t) => {
  const writes = simulateTransaction(t);
  await deliver(question, {...question, correctIndex: 2});
  const stats = writes["Config/QuestionStats"];
  assert.equal(stats.Version, 4148);
  assert.ok(stats.UpdatedAt);
  assert.equal(stats.TotalQuestions, undefined);
  assert.equal(stats.PerBank, undefined);
  assert.deepEqual(writes["QuestionChanges/event1"], {
    version: 4148, questionId: "q1", requiresFullSync: false,
  });
});

test("republicação sem mudança de conteúdo não incrementa a versão", async (t) => {
  const writes = simulateTransaction(t);
  await deliver(question, {...question, UploadedAt: 1234});
  assert.deepEqual(writes, {});
});

test("reentrega não duplica o histórico nem o contador", async (t) => {
  const writes = simulateTransaction(t, true);
  await deliver(null, question);
  assert.deepEqual(writes, {});
});

test("exclusão registra o ID e atualiza contagens", async (t) => {
  const writes = simulateTransaction(t);
  await deliver(question, null);
  assert.equal(writes["QuestionChanges/event1"].questionId, "q1");
  assert.ok(writes["Config/QuestionStats"].TotalQuestions);
  assert.ok(writes["Config/QuestionStats"].PerBank.A);
});
