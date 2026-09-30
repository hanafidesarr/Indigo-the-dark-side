using UnityEngine;

public class ReverseManualClock : MonoBehaviour
{
    [Header("CLOCK HANDS")]

    [Tooltip("Jarum jam.")]
    public Transform hourHand;

    [Tooltip("Jarum menit.")]
    public Transform minuteHand;

    [Tooltip("Jarum detik.")]
    public Transform secondHand;


    [Header("CLOCK TIME")]

    [Tooltip("Waktu awal jam.")]
    [Range(0, 23)]
    public int startHour = 12;

    [Range(0, 59)]
    public int startMinute = 0;

    [Range(0, 59)]
    public int startSecond = 0;


    [Header("REVERSE SETTINGS")]

    [Tooltip("Jika aktif, jam berjalan mundur.")]
    public bool reverseTime = true;

    [Tooltip("Kecepatan waktu. 1 = waktu normal.")]
    public float timeSpeed = 1f;


    private float currentTime;


    private void Start()
    {
        currentTime =
            (startHour * 3600f) +
            (startMinute * 60f) +
            startSecond;

        UpdateClockHands();
    }

    private float secondTimer = 0f;

    private void Update()
    {
        secondTimer += Time.deltaTime;

        if (secondTimer >= 1f)
        {
            secondTimer -= 1f;

            if (reverseTime)
            {
                currentTime -= 1f;
            }
            else
            {
                currentTime += 1f;
            }

            // Tetap berada dalam 24 jam
            if (currentTime < 0f)
            {
                currentTime += 86400f;
            }

            if (currentTime >= 86400f)
            {
                currentTime -= 86400f;
            }

            UpdateClockHands();
        }
    }


    private void UpdateClockHands()
    {
        float totalSeconds =
            currentTime;


        // =====================================================
        // SECOND HAND
        // =====================================================

        float seconds =
            Mathf.Floor(currentTime % 60f);

        float secondAngle =
            seconds * 6f;


        // =====================================================
        // MINUTE HAND
        // =====================================================

        float totalMinutes =
            totalSeconds / 60f;

        float minuteAngle =
            totalMinutes * 6f;


        // =====================================================
        // HOUR HAND
        // =====================================================

        float totalHours =
            totalSeconds / 3600f;

        float hourAngle =
            totalHours * 30f;


        // =====================================================
        // APPLY ROTATION
        // =====================================================

        if (secondHand != null)
        {
            secondHand.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    secondAngle
                );
        }


        if (minuteHand != null)
        {
            minuteHand.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    minuteAngle
                );
        }


        if (hourHand != null)
        {
            hourHand.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    hourAngle
                );
        }
    }
}