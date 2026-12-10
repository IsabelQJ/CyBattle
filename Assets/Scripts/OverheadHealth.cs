using UnityEngine;
using UnityEngine.UI;

// Nombre y barra de vida flotando sobre un jugador. No guarda vida propia: copia cada
// frame la barra del HUD (NickNamesScript.healthbars), que es donde DisplayColor guarda
// la vida y que ya está sincronizada en todos los clientes. DisplayColor lo agrega a
// todos los jugadores menos al propio (su vida se ve en el HUD y aquí taparía la mira).
public class OverheadHealth : MonoBehaviour
{
  [Tooltip("Altura sobre los pies del jugador, en metros.")]
  public float height = 3.3f;
  [Tooltip("Tamaño en metros de un píxel del canvas.")]
  public float worldScale = 0.01f;

  const float Width = 160f;
  const float BarHeight = 14f;

  private NickNamesScript nickNames;
  private PlayerMovement movement;
  private Renderer bodyRenderer;
  private Canvas canvas;
  private RectTransform root;
  private Text nameText;
  private RectTransform fillRect;
  private Image fillImage;
  private int slot = -1;

  private void Start()
  {
    GameObject namesObject = GameObject.Find("namesBG");
    if (namesObject == null)
    {
      enabled = false;
      return;
    }
    nickNames = namesObject.GetComponent<NickNamesScript>();
    movement = GetComponent<PlayerMovement>();
    if (transform.childCount > 1)
    {
      // AssignColor pinta este renderer con el color (o equipo) del jugador.
      bodyRenderer = transform.GetChild(1).GetComponent<Renderer>();
    }
    Build();
  }

  void Build()
  {
    GameObject canvasObject = new GameObject("OverheadHealth", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
    canvasObject.layer = gameObject.layer;
    root = canvasObject.GetComponent<RectTransform>();
    root.SetParent(transform, false);
    root.sizeDelta = new Vector2(Width, 50f);
    root.localScale = Vector3.one * worldScale;
    canvas = canvasObject.GetComponent<Canvas>();
    canvas.renderMode = RenderMode.WorldSpace;
    // Más resolución para que el texto no se vea borroso en el mundo.
    canvasObject.GetComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;

    Font font = nickNames.names.Length > 0 && nickNames.names[0] != null
        ? nickNames.names[0].font
        : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    nameText = CreateChild<Text>("Name", root, new Vector2(0f, 0.4f), new Vector2(1f, 1f));
    nameText.font = font;
    nameText.fontSize = 26;
    nameText.fontStyle = FontStyle.Bold;
    nameText.alignment = TextAnchor.MiddleCenter;
    nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
    nameText.raycastTarget = false;
    Outline outline = nameText.gameObject.AddComponent<Outline>();
    outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
    outline.effectDistance = new Vector2(1.5f, -1.5f);

    Image background = CreateChild<Image>("Bar", root, new Vector2(0f, 0f), new Vector2(1f, 0f));
    RectTransform barRect = background.rectTransform;
    barRect.sizeDelta = new Vector2(0f, BarHeight);
    barRect.anchoredPosition = new Vector2(0f, BarHeight * 0.5f);
    background.color = new Color(0f, 0f, 0f, 0.6f);
    background.raycastTarget = false;

    // El relleno se encoge moviendo su ancla derecha; así no hace falta un sprite.
    fillImage = CreateChild<Image>("Fill", barRect, Vector2.zero, Vector2.one);
    fillRect = fillImage.rectTransform;
    fillRect.offsetMin = new Vector2(2f, 2f);
    fillRect.offsetMax = new Vector2(-2f, -2f);
    fillImage.raycastTarget = false;

    canvas.enabled = false;
  }

  T CreateChild<T>(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax) where T : Graphic
  {
    GameObject go = new GameObject(name, typeof(RectTransform), typeof(T));
    go.layer = gameObject.layer;
    RectTransform rect = go.GetComponent<RectTransform>();
    rect.SetParent(parent, false);
    rect.anchorMin = anchorMin;
    rect.anchorMax = anchorMax;
    rect.offsetMin = Vector2.zero;
    rect.offsetMax = Vector2.zero;
    return go.GetComponent<T>();
  }

  private void LateUpdate()
  {
    if (canvas == null)
    {
      return;
    }
    string playerName = PlayerIdentity.NameOf(gameObject);
    slot = FindSlot(playerName);
    Camera cam = Camera.main;

    // Se muestra solo si el jugador ya eligió color, está vivo y la partida sigue.
    bool visible = cam != null && slot >= 0 && movement != null && !movement.isDead && !movement.gameOver;
    canvas.enabled = visible;
    if (!visible)
    {
      return;
    }

    root.position = transform.position + Vector3.up * height;
    // Misma orientación que la cámara: siempre de frente y sin deformarse.
    root.rotation = cam.transform.rotation;

    if (nameText.text != playerName)
    {
      nameText.text = playerName;
    }
    if (bodyRenderer != null)
    {
      Color body = bodyRenderer.material.color;
      nameText.color = new Color(body.r, body.g, body.b, 1f);
    }

    float health = Mathf.Clamp01(nickNames.healthbars[slot].fillAmount);
    fillRect.anchorMax = new Vector2(health, 1f);
    // Verde con vida llena, amarillo a la mitad, rojo casi sin vida.
    fillImage.color = health > 0.5f
        ? Color.Lerp(Color.yellow, Color.green, (health - 0.5f) * 2f)
        : Color.Lerp(Color.red, Color.yellow, health * 2f);
  }

  int FindSlot(string playerName)
  {
    // Se reutiliza el lugar anterior mientras siga siendo de este jugador.
    if (slot >= 0 && slot < nickNames.names.Length && IsActiveSlot(slot, playerName))
    {
      return slot;
    }
    for (int i = 0; i < nickNames.names.Length; i++)
    {
      if (IsActiveSlot(i, playerName))
      {
        return i;
      }
    }
    return -1;
  }

  bool IsActiveSlot(int i, string playerName)
  {
    return nickNames.names[i].text == playerName && nickNames.names[i].gameObject.activeSelf;
  }
}
