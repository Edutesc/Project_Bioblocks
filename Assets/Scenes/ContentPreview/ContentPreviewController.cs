using System;
using System.Collections.Generic;
using BioBlocks.Content;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ContentPreviewController : MonoBehaviour
{
    [Serializable]
    public sealed class Example
    {
        public string title;
        public ContentDocument document;
    }

    [Serializable]
    public sealed class Illustration
    {
        public string path;
        public Sprite sprite;
    }

    [SerializeField] private ContentRenderer reader;
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private Button previous;
    [SerializeField] private Button next;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private List<Example> examples = new();
    [SerializeField] private List<Illustration> illustrations = new();
    private int index;

    private void Start()
    {
        previous.onClick.AddListener(() => Show(index - 1));
        next.onClick.AddListener(() => Show(index + 1));
        Show(0);
    }

    private Sprite Resolve(string path) => illustrations.Find(item => item.path == path)?.sprite;

    public void Show(int position)
    {
        if (examples.Count == 0)
        {
            title.text = "Adicione exemplos no Inspector";
            return;
        }
        index = (position + examples.Count) % examples.Count;
        var example = examples[index];
        if (!reader.TryRender(example.document, Resolve, out var error))
        {
            title.text = error;
            return;
        }
        title.text = $"{index + 1} / {examples.Count}     {example.title}";
        scroll.StopMovement();
        scroll.content.anchoredPosition = Vector2.zero;
    }

    [ContextMenu("Atualizar exemplo em Play Mode")]
    private void RefreshExample()
    {
        if (Application.isPlaying) Show(index);
    }
}
