using System;
using System.Collections.Generic;
using UnityEngine;

namespace BioBlocks.Content
{
    [RequireComponent(typeof(RectTransform), typeof(ContentBlockFactory))]
    public sealed class ContentRenderer : MonoBehaviour
    {
        [SerializeField] private ContentStyleConfig style;
        private readonly List<ContentBlockView> views = new();
        private RectTransform Root => (RectTransform)transform;
        private float lastWidth;

        // O provedor mantém a propriedade dos sprites. Apenas os blocos pertencem ao leitor.
        public bool TryRender(ContentDocument document, Func<string, Sprite> resolveImage, out string error)
        {
            if (!ContentDocumentValidator.TryValidate(document, out error)) return false;
            if (!style)
            {
                error = "Estilo de conteúdo ausente.";
                return false;
            }

            var factory = GetComponent<ContentBlockFactory>();
            foreach (var view in views)
            {
                view.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(view.gameObject);
                else DestroyImmediate(view.gameObject);
            }
            views.Clear();
            foreach (var block in document.blocks)
            {
                var view = factory.Create(block, style, transform, resolveImage);
                view.name = block.blockId;
                views.Add(view);
            }
            RefreshLayout();
            return true;
        }

        private void LateUpdate()
        {
            if (views.Count > 0 && !Mathf.Approximately(lastWidth, Root.rect.width))
                RefreshLayout();
        }

        public void RefreshLayout()
        {
            lastWidth = Root.rect.width;
            float width = Mathf.Max(1, lastWidth - 2 * style.horizontalPadding);
            float top = style.verticalPadding;
            for (int i = 0; i < views.Count; i++)
            {
                if (i > 0) top += style.blockSpacing;
                var view = views[i];
                float height = view.Layout(width);
                ContentBlockView.Place((RectTransform)view.transform, width, height, top);
                top += height;
            }
            Root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, top + style.verticalPadding);
        }
    }
}
