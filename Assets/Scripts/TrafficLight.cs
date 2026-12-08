using UnityEngine;

public class TrafficLight : MonoBehaviour
{
    [SerializeField] private GameObject redLight;
    [SerializeField] private GameObject yellowLight;
    [SerializeField] private GameObject greenLight;
    [SerializeField] private float timer = 10f;

    public bool GO = false;

    void Start()
    {
        redLight.SetActive(true);
        yellowLight.SetActive(false);
        greenLight.SetActive(false);
    }


    void Update()
    {
        timer -= Time.deltaTime;

        if(timer <= 3f && timer > 0f && !GO)
        {
            yellowLight.SetActive(true);
            redLight.SetActive(false);
            greenLight.SetActive(false);
        }
        else if (timer <= 0f && !GO)
        {
            yellowLight.SetActive(false);
            redLight.SetActive(false);
            greenLight.SetActive(true);

            timer = 10f; // Reset timer
            GO = true;
        }
    }
}
