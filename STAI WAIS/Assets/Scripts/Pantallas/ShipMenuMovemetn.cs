using UnityEngine;
using System.Collections;

public class ShipMenuMovemetn : MonoBehaviour
{
    [Header("Aparición")]
    public float startY = -7f;
    public float targetY = -2f;
    public float riseSpeed = 2f;
    [Header("Movimiento horizontal")]
    public float horizontalRange = 1.5f;
    public float moveSpeed = 2f;
    public float minWait = 1f;
    public float maxWait = 3f;
    private float centerX;
    private float targetX;
    private float velocityX;
    private bool arrived = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        centerX = transform.position.x;
        targetX = centerX;

        transform.position = new Vector3(centerX, startY, transform.position.z);
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 position = transform.position;

        // La nave sube hasta su altura inicial
        if (!arrived)
        {
            position.y = Mathf.MoveTowards(
                position.y,
                targetY,
                riseSpeed * Time.deltaTime
            );

            transform.position = position;

            if (Mathf.Approximately(position.y, targetY))
            {
                arrived = true;
                StartCoroutine(HorizontalMovement());
            }
        }
        else
        {
            // Movimiento horizontal suave
            position.x = Mathf.SmoothDamp(
                position.x,
                targetX,
                ref velocityX,
                moveSpeed
            );

            transform.position = position;
        }
    }
    IEnumerator HorizontalMovement()
    {
        while (true)
        {
            yield return new WaitForSeconds(
                Random.Range(minWait, maxWait)
            );

            targetX = centerX + Random.Range(
                -horizontalRange,
                horizontalRange
            );
        }
    }
}
