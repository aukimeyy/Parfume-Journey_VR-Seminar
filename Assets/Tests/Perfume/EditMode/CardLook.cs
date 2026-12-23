using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Perfume.Tests
{
    /// <summary>Phase 6.3: every card can be read: text at least this many mm high on a board that hides the desert, and all of it fits.</summary>
    static class CardLook
    {
        public static void Check(WorldCard card, float leastText)
        {
            Assert.GreaterOrEqual(card.GetComponentInChildren<Image>(true).color.a, 0.87f, $"{card.name}: the board");
            foreach (var text in card.GetComponentsInChildren<TMP_Text>(true))
            {
                Assert.GreaterOrEqual(text.fontSize, leastText, $"{card.name}: {text.name}");
                Assert.IsTrue(!text.enableAutoSizing || text.fontSizeMin >= leastText, $"{card.name}: {text.name} never shrinks below that");
            }
        }

        public static void Fits(WorldCard card, string line, string words)
        {
            var text = card.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == line);
            var room = text.rectTransform.rect.size;
            var size = text.enableAutoSizing ? text.fontSizeMin : text.fontSize;
            var auto = (text.enableAutoSizing, text.fontSize);
            text.enableAutoSizing = false;
            text.fontSize = size;
            var needs = text.GetPreferredValues(words, room.x, 0f);
            (text.enableAutoSizing, text.fontSize) = auto;
            Assert.LessOrEqual(needs.y, room.y, $"{card.name}: {line} fits its height");
            foreach (var word in words.Split(' ', '\n'))
                Assert.LessOrEqual(text.GetPreferredValues(word).x, room.x, $"{card.name}: '{word}'");
        }
    }
}
