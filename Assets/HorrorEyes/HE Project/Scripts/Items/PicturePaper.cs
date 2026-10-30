// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
// using UnityEngine.UI;

// public class PicturePaper : MonoBehaviour
// {
//     public enum effectType
//     {
//         Null,
//         EnemyCall,
//         EnemyAlwaysSeePlayer,
//         UnlimitedStamina,
//         AddEyePills,
//         Random,
//         RandomBad
//     }

//     public effectType m_pictureEffectType;
//     private Animation m_paperAnimation;
//     public int pictureLayer = 12;
//     public string m_idleAnimationName;
//     public string m_showAnimationName;
//     public string m_readAnimationName;
//     public AudioClip m_pickupSound;
//     public AudioClip[] m_readSound;
//     public Sprite m_pictureIconUI;

//     [Header("UI")]
//     public GameObject paperUIText; 
    
//     private void Awake()
//     {
//         m_paperAnimation = GetComponent<Animation>();
//         if (paperUIText != null)
//             paperUIText.SetActive(false);
//     }

//     public void ShowPaper()
//     {
//         foreach (Transform child in transform.GetChild(0))
//         {
//             child.gameObject.layer = pictureLayer;
//         }
//         m_paperAnimation.Play(m_showAnimationName);
//         // tampilkan text
//         if (paperUIText != null)
//             paperUIText.SetActive(true);
//     }

//     public void ReadPaper()
//     {
//         m_paperAnimation.Play(m_readAnimationName);
//         int r = Random.Range(0, m_readSound.Length);
//         AudioSource.PlayClipAtPoint(m_readSound[r],transform.position);
//         if (paperUIText != null)
//             paperUIText.SetActive(false);
//     }



// }



using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PicturePaper : MonoBehaviour
{
    public enum effectType
    {
        Null,
        EnemyCall,
        EnemyAlwaysSeePlayer,
        UnlimitedStamina,
        AddEyePills,
        Random,
        RandomBad
    }

    [Header("Paper Settings")]
    public effectType m_pictureEffectType;
    private Animation m_paperAnimation;
    public int pictureLayer = 12;
    public string m_idleAnimationName;
    public string m_showAnimationName;
    public string m_readAnimationName;
    public AudioClip m_pickupSound;
    public AudioClip[] m_readSound;
    public Sprite m_pictureIconUI;

    [Header("UI")]
    public GameObject paperUI;   // drag Canvas yang berisi text + button
    public Button closeButton;   // drag button close di Inspector


    private GameControll gameController;

    private void Awake()
    {
        m_paperAnimation = GetComponent<Animation>();

        gameController = FindObjectOfType<GameControll>();

        if (paperUI != null)
            paperUI.SetActive(false);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePaper);
    }


    public void ShowPaper()
    {
        foreach (Transform child in transform.GetChild(0))
        {
            child.gameObject.layer = pictureLayer;
        }
        m_paperAnimation.Play(m_showAnimationName);
    }

    public void ReadPaper()
    {
        m_paperAnimation.Play(m_readAnimationName);
        int r = Random.Range(0, m_readSound.Length);
        AudioSource.PlayClipAtPoint(m_readSound[r], transform.position);

        if (paperUI != null)
        {
            var txt = paperUI.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.text = LocalizationManager.Get(txt.text);
            }
            paperUI.SetActive(true);
        }

        // 🔒 lock player
        if (gameController != null && gameController.player != null)
        {
            gameController.player.locked = true;
        }
    }

    public void ClosePaper()
    {
        if (paperUI != null)
            paperUI.SetActive(false);


        // 🔓 unlock player
        if (gameController != null && gameController.player != null)
        {
            gameController.player.locked = false;
        }
        
        // kasih sinyal ke Interact bahwa paper harus ditutup
        var interact = FindObjectOfType<Interact>();
        if (interact != null)
        {
            interact.ForceClosePaper(this);
        }
    }

}
