using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Controles táctiles para jugar en el celular: deslizar el dedo a los lados cambia de carril,
/// hacia arriba salta y hacia abajo se desliza (un gesto por toque). Arrastrar el mouse hace lo mismo.
/// Se crea solo al cargar el juego (no va en ninguna escena) y ContestantController lee los gestos
/// con ConsumeLane, ConsumeJump y ConsumeSlide. Los toques que empiezan sobre un botón se ignoran.
/// </summary>
public class TouchControls : MonoBehaviour
{
    public static TouchControls Instance { get; private set; }

    /// <summary>true en el navegador de un celular o tableta (para cambiar los textos de ayuda).</summary>
    public static bool IsMobile => Application.isMobilePlatform;

    private static readonly List<RaycastResult> UiHits = new List<RaycastResult>();

    private bool tracking;
    private int trackedFinger;
    private Vector2 startPosition;
    private bool gestureUsed;

    private int pendingLane;
    private float laneAt = -1f;
    private float jumpAt = -1f;
    private float slideAt = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateOnStart()
    {
        if (Instance != null) return;
        var go = new GameObject("TouchControls");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<TouchControls>();
    }

    // ---------- Lo que lee el concursante ----------

    /// <summary>−1 izquierda, 1 derecha o 0 si no hubo deslizamiento lateral reciente.</summary>
    public static int ConsumeLane()
    {
        if (Instance == null || !Instance.IsFresh(Instance.laneAt)) return 0;
        Instance.laneAt = -1f;
        return Instance.pendingLane;
    }

    public static bool ConsumeJump()
    {
        if (Instance == null || !Instance.IsFresh(Instance.jumpAt)) return false;
        Instance.jumpAt = -1f;
        return true;
    }

    public static bool ConsumeSlide()
    {
        if (Instance == null || !Instance.IsFresh(Instance.slideAt)) return false;
        Instance.slideAt = -1f;
        return true;
    }

    private bool IsFresh(float time)
    {
        BalanceConfig b = GameManager.Instance != null ? GameManager.Instance.Balance : null;
        return time >= 0f && b != null && Time.unscaledTime - time <= b.SwipeBufferTime;
    }

    // ---------- Lectura de gestos ----------

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Balance == null)
        {
            tracking = false;
            return;
        }

        if (Input.touchCount > 0) ReadTouches(gm.Balance);
        else
        {
            if (tracking && trackedFinger >= 0) tracking = false;   // el dedo se fue sin avisar
            ReadMouse(gm.Balance);
        }
    }

    private void ReadTouches(BalanceConfig b)
    {
        bool fingerFound = false;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (!tracking && touch.phase == TouchPhase.Began)
            {
                if (StartsOnButton(touch.position)) continue;
                Begin(touch.fingerId, touch.position);
                fingerFound = true;
            }
            else if (tracking && touch.fingerId == trackedFinger)
            {
                fingerFound = true;
                Track(touch.position, b);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) tracking = false;
            }
        }
        if (tracking && !fingerFound) tracking = false;
    }

    // Arrastrar con el mouse: sirve para probar en la PC (los toques no pasan por aquí).
    private void ReadMouse(BalanceConfig b)
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (!StartsOnButton(Input.mousePosition)) Begin(-1, Input.mousePosition);
        }
        else if (tracking && trackedFinger < 0)
        {
            Track(Input.mousePosition, b);
            if (!Input.GetMouseButton(0)) tracking = false;
        }
    }

    private void Begin(int finger, Vector2 position)
    {
        tracking = true;
        trackedFinger = finger;
        startPosition = position;
        gestureUsed = false;
    }

    private void Track(Vector2 position, BalanceConfig b)
    {
        if (gestureUsed) return;
        Vector2 delta = position - startPosition;
        if (delta.magnitude < b.SwipeMinDistance * Screen.height) return;

        gestureUsed = true;
        float now = Time.unscaledTime;
        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
        {
            pendingLane = delta.x > 0f ? 1 : -1;
            laneAt = now;
        }
        else if (delta.y > 0f) jumpAt = now;
        else slideAt = now;
    }

    // true si el dedo empieza sobre un botón de la interfaz (por ejemplo «¡Acusar!»).
    private static bool StartsOnButton(Vector2 position)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;
        UiHits.Clear();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = position }, UiHits);
        return UiHits.Count > 0 && UiHits[0].gameObject.GetComponentInParent<Selectable>() != null;
    }
}
