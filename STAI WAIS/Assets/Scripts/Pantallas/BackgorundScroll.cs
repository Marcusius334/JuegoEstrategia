
using UnityEngine;

public class BackgorundScroll : MonoBehaviour
{
    public RectTransform background1;
    public RectTransform background2;

    public float scrollSpeed = 100f;

    private float backgroundHeight;
    private float previousHeight;

    void Start()
    {
        UpdateBackgroundHeight();
        PositionBackgrounds();
    }

    void Update()
    {
        // Comprobar si ha cambiado el tamaño de las imágenes
        if (!Mathf.Approximately(background1.rect.height, previousHeight))
        {
            UpdateBackgroundHeight();
            PositionBackgrounds();
        }

        float movement = scrollSpeed * Time.deltaTime;

        background1.anchoredPosition += Vector2.down * movement;
        background2.anchoredPosition += Vector2.down * movement;

        // Recolocar cuando background1 sale por abajo
        if (background1.anchoredPosition.y <= -backgroundHeight)
        {
            background1.anchoredPosition = new Vector2(
                background1.anchoredPosition.x,
                background2.anchoredPosition.y + backgroundHeight
            );
        }

        // Recolocar cuando background2 sale por abajo
        if (background2.anchoredPosition.y <= -backgroundHeight)
        {
            background2.anchoredPosition = new Vector2(
                background2.anchoredPosition.x,
                background1.anchoredPosition.y + backgroundHeight
            );
        }
    }

    void UpdateBackgroundHeight()
    {
        backgroundHeight = background1.rect.height;
        previousHeight = backgroundHeight;
    }

    void PositionBackgrounds()
    {
        float y1 = background1.anchoredPosition.y;
        float y2 = background2.anchoredPosition.y;

        // Comprobar cuál de las imágenes está más arriba
        if (y1 > y2)
        {
            background2.anchoredPosition = new Vector2(
                background2.anchoredPosition.x,
                y1 - backgroundHeight
            );
        }
        else
        {
            background1.anchoredPosition = new Vector2(
                background1.anchoredPosition.x,
                y2 - backgroundHeight
            );
        }
    }
}
