using UnityEngine;
using UnityEngine.UI;

public class SelectLineScript : MonoBehaviour{
    private Image lineImage;
    private RectTransform rect;

    [SerializeField] Image arrowImage;

    private void Awake(){
        lineImage = GetComponent<Image>();
        rect = GetComponent<RectTransform>();

        if (lineImage != null)
        {
            lineImage.raycastTarget = false;
        }
    }

    public void Setup(Vector2 startPosition, Vector2 endPosition, float transparency)
    {
        Vector2 direction = endPosition - startPosition;
        float distance = direction.magnitude;

        rect.anchoredPosition = startPosition + direction * 0.5f;
        rect.sizeDelta = new Vector2(distance, rect.sizeDelta.y);

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);

        lineImage.color = new (1f, 1f, 1f, transparency);
        arrowImage.color = new (1f, 1f, 1f, transparency);
    }
}
