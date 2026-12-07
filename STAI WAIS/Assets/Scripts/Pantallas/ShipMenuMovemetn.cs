
using UnityEngine;

public class ShipMovement : MonoBehaviour
{
    public RectTransform ship;
    public RectTransform canvas;

    [Header("Movimiento vertical")]
    public float verticalSpeed = 200f;

    [Range(0f, 1f)]
    public float targetHeight = 0.3f;

    [Header("Movimiento horizontal")]
    public float horizontalSpeed = 200f;

    [Range(0.1f, 1f)]
    public float horizontalRange = 0.45f;

    public float minWaitTime = 0.5f;
    public float maxWaitTime = 1.5f;

    private bool movingHorizontally = false;

    private float targetX;
    private float nextMovementTime;

    void Start()
    {
        // Aparecer debajo de la pantalla
        ship.anchoredPosition = new Vector2(
            ship.anchoredPosition.x,
            -canvas.rect.height / 2f - ship.rect.height
        );
    }

    void Update()
    {
        float screenHeight = canvas.rect.height;

        // Altura objetivo
        float targetY = -screenHeight / 2f +
                        screenHeight * targetHeight;

        if (!movingHorizontally)
        {
            // Movimiento vertical
            ship.anchoredPosition += Vector2.up *
                verticalSpeed * Time.deltaTime;

            if (ship.anchoredPosition.y >= targetY)
            {
                movingHorizontally = true;

                // Primer movimiento horizontal
                ChooseNewTarget();
            }
        }
        else
        {
            MoveHorizontally();
        }
    }

    void MoveHorizontally()
    {
        Vector2 position = ship.anchoredPosition;

        position.x = Mathf.MoveTowards(
            position.x,
            targetX,
            horizontalSpeed * Time.deltaTime
        );

        ship.anchoredPosition = position;

        // Cuando llega al destino, esperar antes de elegir otro
        if (Mathf.Approximately(position.x, targetX))
        {
            if (Time.time >= nextMovementTime)
            {
                ChooseNewTarget();
            }
        }
    }

    void ChooseNewTarget()
    {
        float screenWidth = canvas.rect.width;

        // Límites horizontales
        float leftLimit = -screenWidth / 2f + ship.rect.width / 2f;

        float rightLimit = -screenWidth / 2f +
                           screenWidth * horizontalRange -
                           ship.rect.width / 2f;

        // Elegir una posición aleatoria
        targetX = Random.Range(leftLimit, rightLimit);

        // Tiempo aleatorio antes del siguiente movimiento
        nextMovementTime = Time.time +
            Random.Range(minWaitTime, maxWaitTime);
    }
}
