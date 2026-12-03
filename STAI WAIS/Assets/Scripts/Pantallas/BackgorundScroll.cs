using UnityEngine;

public class BackgorundScroll : MonoBehaviour
{
    public Transform background1;
    public Transform background2;

    public float scrollSpeed = 1f;

    private float backgroundHeight;
    private Camera mainCamera;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        mainCamera = Camera.main;

        backgroundHeight = background1.GetComponent<SpriteRenderer>().bounds.size.y;
    }

    // Update is called once per frame
    void Update()
    {
        float movement = scrollSpeed * Time.deltaTime;

        background1.position += Vector3.down * movement;
        background2.position += Vector3.down * movement;

        float cameraBottom = mainCamera.transform.position.y -mainCamera.orthographicSize;

        if (background1.position.y + backgroundHeight / 2< cameraBottom)
        {
            background1.position = new Vector3(background1.position.x,background2.position.y + backgroundHeight,background1.position.z);
        }

        if (background2.position.y + backgroundHeight / 2< cameraBottom)
        {
            background2.position = new Vector3(background2.position.x,background1.position.y + backgroundHeight,background2.position.z);
        }
    }
}
