using System.Collections.Generic;
using Perfume;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// The start panel in Core, set up by the experimenter: participant ID (keypad), world code, then a check screen
/// with the tick for the signed consent form. Built by "6a Build Core".
/// </summary>
public static partial class PerfumeSetup
{
    // Keypad: 1-9 and 0, then A-Z. Participants are P01, P02 ...; test runs T01, T02 ...
    const string k_IdKeys = "1234567890ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    /// <summary>Start panel, 32 x 30 cm: the ID, then the world code, then "Is this correct?" with the consent tick.</summary>
    static void BuildParticipantPanel(Transform parent, SessionManager manager, WorldRegistry registry)
    {
        var root = new GameObject("Participant ID Panel");
        root.transform.SetParent(parent, false);
        var panel = root.AddComponent<ParticipantIdPanel>();
        var board = Hex("#FAF8F4");
        board.a = 0.97f;
        var ink = Hex("#1F1C19");
        var soft = Hex("#6E665C");
        var sand = Hex("#C9A57A");
        var pale = Hex("#E9E5DE");
        var alert = Hex("#9A3B26");

        var canvas = WorldCanvas("Start Panel", root.transform, new Vector2(320f, 300f), new Vector3(0f, 1.4f, 0.6f), Quaternion.identity, true);
        var group = canvas.gameObject.AddComponent<CanvasGroup>();
        Panel(canvas, board);

        // Entry: title, instruction, display, keypad.
        var entry = Area(canvas, "Entry");
        var title = Text(entry, "Title", "WELCOME", 14f, FontStyles.Normal, new Vector2(0.05f, 0.9f), new Vector2(0.95f, 0.97f), ink, TextAlignmentOptions.Center);
        title.characterSpacing = 8f;
        Text(entry, "Instruction", "Please enter the same ID you set in the pre-survey", 8.5f, FontStyles.Normal, new Vector2(0.05f, 0.84f), new Vector2(0.95f, 0.9f), soft, TextAlignmentOptions.Center);
        var displayBox = Box(entry, "Display Box", new Vector2(0.3f, 0.73f), new Vector2(0.7f, 0.83f), pale);
        var display = Text(displayBox, "Display", "_ _ _", 18f, FontStyles.Bold, Vector2.zero, Vector2.one, ink, TextAlignmentOptions.Center);
        display.characterSpacing = 10f;
        var hint = Text(entry, "Hint", "", 7f, FontStyles.Italic, new Vector2(0.05f, 0.675f), new Vector2(0.95f, 0.725f), soft, TextAlignmentOptions.Center);

        // Keypad, 10 keys a row (each about 2.9 x 3.2 cm): 1-0, A-J, K-T, U-Z with DEL.
        const float left = 0.04f, width = 0.092f, rowHeight = 0.105f, gap = 0.01f, firstTop = 0.66f;
        var keys = new List<Object>();
        for (var i = 0; i < k_IdKeys.Length; i++)
        {
            var row = i / 10;
            var column = i % 10;
            var top = firstTop - row * (rowHeight + gap);
            var x = left + column * width;
            var (key, _, _) = UIButton(entry, $"Key {k_IdKeys[i]}", k_IdKeys[i].ToString(), new Vector2(x + 0.004f, top - rowHeight), new Vector2(x + width - 0.004f, top), pale, ink, 11f);
            keys.Add(key);
        }

        var lastTop = firstTop - 3 * (rowHeight + gap);
        var (delete, _, _) = UIButton(entry, "Delete Key", "DEL", new Vector2(left + 6 * width + 0.004f, lastTop - rowHeight), new Vector2(left + 10 * width - 0.004f, lastTop), pale, ink, 9f);
        var (ok, _, okLabel) = UIButton(entry, "OK Button", "OK", new Vector2(0.3f, 0.03f), new Vector2(0.7f, 0.03f + rowHeight), sand, ink, 12f);
        okLabel.characterSpacing = 10f;

        // World: one button per registry entry, two in a row.
        var world = Area(canvas, "World");
        Text(world, "Title", "FRAGRANCE WORLD", 14f, FontStyles.Normal, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f), ink, TextAlignmentOptions.Center).characterSpacing = 8f;
        Text(world, "Instruction", "Researcher: choose the code on the session sheet", 8.5f, FontStyles.Normal, new Vector2(0.05f, 0.81f), new Vector2(0.95f, 0.88f), soft, TextAlignmentOptions.Center);
        var worldButtons = new List<Object>();
        var rows = (registry.worlds.Length + 1) / 2;
        var height = Mathf.Min(0.24f, 0.5f / rows);
        for (var i = 0; i < registry.worlds.Length; i++)
        {
            var entryData = registry.worlds[i];
            var x = i % 2 == 0 ? 0.06f : 0.52f;
            var top = 0.78f - i / 2 * height;
            var (button, _, label) = UIButton(world, $"World {entryData.code}", entryData.code.ToString(), new Vector2(x, top - height + 0.02f), new Vector2(x + 0.42f, top), pale, ink, 22f);
            Stretch(label.rectTransform, new Vector2(0f, 0.38f), Vector2.one);
            Text(button.transform, "Name", entryData.fragranceName, 8f, FontStyles.Normal, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.4f), soft, TextAlignmentOptions.Center);
            worldButtons.Add(button);
        }

        var worldMessage = Text(world, "Message", "", 9f, FontStyles.Bold, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.27f), alert, TextAlignmentOptions.Center);
        var (worldBack, _, _) = UIButton(world, "Back Button", "BACK", new Vector2(0.3f, 0.03f), new Vector2(0.7f, 0.135f), pale, ink, 9f);
        world.gameObject.SetActive(false);

        // Check: both again, the consent tick, then Yes / Change.
        var check = Area(canvas, "Check");
        var checkId = Text(check, "ID", "", 28f, FontStyles.Bold, new Vector2(0.05f, 0.79f), new Vector2(0.95f, 0.95f), ink, TextAlignmentOptions.Center);
        checkId.characterSpacing = 10f;
        var checkWorld = Text(check, "World", "", 13f, FontStyles.Normal, new Vector2(0.05f, 0.68f), new Vector2(0.95f, 0.79f), ink, TextAlignmentOptions.Center);
        Text(check, "Correct", "Is this correct?", 9f, FontStyles.Italic, new Vector2(0.05f, 0.6f), new Vector2(0.95f, 0.68f), soft, TextAlignmentOptions.Center);
        var (consent, _, consentLabel) = UIButton(check, "Consent Button", "The consent form is signed", new Vector2(0.08f, 0.4f), new Vector2(0.92f, 0.55f), pale, ink, 9.5f);
        Stretch(consentLabel.rectTransform, new Vector2(0.18f, 0f), Vector2.one);
        consentLabel.alignment = TextAlignmentOptions.Left;
        consentLabel.fontStyle = FontStyles.Normal;
        var tickBox = Box(consent.transform, "Tick Box", new Vector2(0.04f, 0.2f), new Vector2(0.14f, 0.8f), board);
        var tick = Box(tickBox, "Tick", new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.8f), ink);
        var checkMessage = Text(check, "Message", "", 8f, FontStyles.Bold, new Vector2(0.05f, 0.31f), new Vector2(0.95f, 0.39f), alert, TextAlignmentOptions.Center);
        var (yes, _, yesLabel) = UIButton(check, "Yes Button", "YES, START", new Vector2(0.52f, 0.1f), new Vector2(0.92f, 0.27f), sand, ink, 9f);
        yesLabel.characterSpacing = 5f;
        var (change, _, changeLabel) = UIButton(check, "Change Button", "CHANGE", new Vector2(0.08f, 0.1f), new Vector2(0.48f, 0.27f), pale, ink, 9f);
        changeLabel.characterSpacing = 5f;
        check.gameObject.SetActive(false);

        Set(panel, "m_Manager", manager);
        Set(panel, "m_World", world.gameObject);
        Set(panel, "m_WorldButtons", worldButtons.ToArray());
        Set(panel, "m_WorldMessage", worldMessage);
        Set(panel, "m_WorldBack", worldBack);
        Set(panel, "m_CheckWorld", checkWorld);
        Set(panel, "m_CheckMessage", checkMessage);
        Set(panel, "m_Consent", consent);
        Set(panel, "m_ConsentTick", tick.gameObject);
        Set(panel, "m_Panel", group);
        Set(panel, "m_Entry", entry.gameObject);
        Set(panel, "m_Display", display);
        Set(panel, "m_Hint", hint);
        Set(panel, "m_Keys", keys.ToArray());
        Set(panel, "m_KeyChars", k_IdKeys);
        Set(panel, "m_Delete", delete);
        Set(panel, "m_Ok", ok);
        Set(panel, "m_Check", check.gameObject);
        Set(panel, "m_CheckId", checkId);
        Set(panel, "m_Yes", yes);
        Set(panel, "m_Change", change);
        Note("Start panel", "set", "32 x 30 cm, 60 cm in front at start: participant number keypad (0-9, A-Z), DEL, OK, then the world code, then the consent tick and Yes / Change");
    }

    /// <summary>An empty full-size area on a canvas, to show or hide a group of elements together.</summary>
    static Transform Area(Transform canvas, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(canvas, false);
        Stretch(go.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
        return go.transform;
    }

    static Transform Box(Transform parent, string name, Vector2 min, Vector2 max, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), min, max);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return go.transform;
    }
}
