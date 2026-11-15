using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Builds a stand-in "Stage 1" showroom (floor, table, three primitive products, world-space info
/// panel) so the Quest setup can be exercised before the real showroom exists. It deliberately has no
/// XR components: QuestSetup adds those. Never overwrites an existing scene.
/// </summary>
public static class PlaceholderShowroom
{
    const string k_MaterialFolder = "Assets/Materials/Placeholder";

    [MenuItem("Tools/Quest Setup/0 Build Placeholder Showroom", priority = 0)]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(QuestSetup.k_ScenePath) != null)
        {
            Debug.Log($"[QuestSetup] {QuestSetup.k_ScenePath} already exists; placeholder showroom not rebuilt.");
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = QuestSetup.k_FloorName;
        floor.transform.localScale = new Vector3(1.2f, 1f, 1.2f);
        floor.GetComponent<Renderer>().sharedMaterial = Material("Floor", new Color(0.55f, 0.55f, 0.58f));

        var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
        table.name = QuestSetup.k_TableName;
        table.transform.position = new Vector3(0f, 0.4f, 0f);
        table.transform.localScale = new Vector3(1.6f, 0.8f, 0.7f);
        table.GetComponent<Renderer>().sharedMaterial = Material("Table", new Color(0.35f, 0.25f, 0.18f));

        Product(0, PrimitiveType.Cube, new Vector3(-0.5f, 0.875f, 0f), Vector3.one * 0.15f, new Color(0.85f, 0.2f, 0.2f));
        Product(1, PrimitiveType.Sphere, new Vector3(-0.15f, 0.88f, 0f), Vector3.one * 0.16f, new Color(0.2f, 0.45f, 0.85f));
        Product(2, PrimitiveType.Cylinder, new Vector3(0.15f, 0.9f, 0f), new Vector3(0.1f, 0.1f, 0.1f), new Color(0.2f, 0.7f, 0.35f));

        BuildInfoPanel();

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(QuestSetup.k_ScenePath));
        EditorSceneManager.SaveScene(scene, QuestSetup.k_ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"[QuestSetup] Built placeholder showroom at {QuestSetup.k_ScenePath}.");
    }

    static void Product(int index, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
    {
        if (index >= QuestSetup.k_ProductNames.Length)
            return;

        var product = GameObject.CreatePrimitive(type);
        product.name = QuestSetup.k_ProductNames[index];
        product.transform.position = position;
        product.transform.localScale = scale;
        product.GetComponent<Renderer>().sharedMaterial = Material(product.name, color);
    }

    static void BuildInfoPanel()
    {
        var canvasObject = new GameObject(QuestSetup.k_CanvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = LayerMask.NameToLayer("UI");
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var canvasRect = (RectTransform)canvasObject.transform;
        canvasRect.sizeDelta = new Vector2(600f, 400f);
        canvasRect.position = new Vector3(0f, 1.6f, 1.5f);
        canvasRect.localScale = Vector3.one * 0.002f;

        var background = UIObject("Background", canvasRect, typeof(Image));
        Stretch(background);
        background.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.14f, 0.95f);

        var title = UIObject("Title", canvasRect, typeof(Text));
        title.anchorMin = new Vector2(0f, 0.45f);
        title.anchorMax = Vector2.one;
        title.offsetMin = new Vector2(30f, 0f);
        title.offsetMax = new Vector2(-30f, -20f);
        Label(title.GetComponent<Text>(), "Placeholder showroom\nPick up a product, or press the button.", 36);

        // Button root keeps the raycast target; the child "Visual" is what a poke affordance can push in.
        var button = UIObject(QuestSetup.k_ButtonName, canvasRect, typeof(Image), typeof(Button));
        button.anchorMin = button.anchorMax = new Vector2(0.5f, 0.22f);
        button.sizeDelta = new Vector2(280f, 90f);
        button.GetComponent<Image>().color = new Color(0.05f, 0.25f, 0.5f);

        var visual = UIObject("Visual", button, typeof(Image));
        Stretch(visual);
        var visualImage = visual.GetComponent<Image>();
        visualImage.color = new Color(0.15f, 0.5f, 0.95f);
        visualImage.raycastTarget = false;
        button.GetComponent<Button>().targetGraphic = visualImage;

        var label = UIObject("Label", visual, typeof(Text));
        Stretch(label);
        Label(label.GetComponent<Text>(), "More info", 34);
    }

    static RectTransform UIObject(string name, Transform parent, params System.Type[] components)
    {
        var go = new GameObject(name, components);
        go.layer = LayerMask.NameToLayer("UI");
        var rect = go.GetComponent<RectTransform>();
        if (rect == null)
            rect = go.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static void Label(Text text, string content, int size)
    {
        text.text = content;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    static Material Material(string name, Color color)
    {
        var path = $"{k_MaterialFolder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;

        System.IO.Directory.CreateDirectory(k_MaterialFolder);
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
