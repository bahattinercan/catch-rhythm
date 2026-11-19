using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public EColor color;
    private int value = 2;
    public EObstacle eObstacle;

    // Start is called before the first frame update
    private void Start()
    {
        value = GameManager.instance.obsValue;
        // random value
        switch (eObstacle)
        {
            case EObstacle.normal:
                value = Random.Range(value - 1, value + 1);
                break;

            case EObstacle.chance:
                value = Random.Range(value - 10, value + 10);
                break;

            case EObstacle.multiplier:
                value = Random.Range(value, value + 1);
                break;

            case EObstacle.divide:
                value = Random.Range(value, value + 1);
                break;

            case EObstacle.minus:
                value = Random.Range(value - 5, value + 10);
                break;

            case EObstacle.plus:
                value = Random.Range(value - 5, value + 5);
                break;

            default:
                break;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(Tags.player))
        {
            PlayerColor pColor = other.GetComponent<PlayerColor>();
            if (color == pColor.color)
            {
                int scoreToAdd = value;
                switch (eObstacle)
                {
                    case EObstacle.normal:
                        scoreToAdd = Mathf.Max(1, value);
                        break;
                    case EObstacle.multiplier:
                        scoreToAdd = Mathf.Max(2, value * 2);
                        CameraShake.Instance?.InduceStress(0.25f);
                        break;
                    case EObstacle.plus:
                        scoreToAdd = Mathf.Max(5, value + 15);
                        break;
                    case EObstacle.divide:
                        scoreToAdd = Mathf.Max(1, value / 2);
                        break;
                    case EObstacle.chance:
                        scoreToAdd = (Random.value > 0.5f) ? (value * 3) : value;
                        break;
                    case EObstacle.minus:
                        scoreToAdd = -Mathf.Abs(value);
                        break;
                    default:
                        scoreToAdd = value;
                        break;
                }
                GameManager.instance.AddScore(scoreToAdd, true, true);
                CameraShake.Instance?.InduceStress(0.12f);
                HapticFeedback.Instance?.TriggerLight();
                GameManager.instance.UpdateScore();
                gameObject.SetActive(false);
            }
            else
            {
                HapticFeedback.Instance?.TriggerHeavy();
                GameManager.instance.Fail();
                gameObject.SetActive(false);
            }
        }
    }
}