using UnityEngine;

public class WaterPuddle : MonoBehaviour
{
    public float cleanStep = 2.5f;   // mỗi lần lau giảm bao nhiêu
    private float currentScale = 10f;

    public void Clean()
    {
        currentScale -= cleanStep;

        if (currentScale <= 0f)
        {
            Destroy(gameObject);
        }
        else
        {
            transform.localScale = new Vector3(
                currentScale,
                currentScale,
                currentScale
            );
        }
    }
}
