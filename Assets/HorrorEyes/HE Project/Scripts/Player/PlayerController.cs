using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityStandardAssets.CrossPlatformInput;
using UnityEngine.UI;
using UnityEngine.EventSystems;


public class PlayerController : MonoBehaviour {

    [Header("GeneralSettings")]
    [Tooltip("Object with GameControll.cs script")]
    public GameControll gameControll;
    [HideInInspector]
    public Inventory inventory;

    [Header("PlayerSettings")]
    [Tooltip("Player walk speed")]
    public float walkSpeed;
    [Tooltip("Player run speed")]
    public float runSpeed;
    [Tooltip("Player crouch speed")]
    public float crouchSpeed;
    [HideInInspector]
    public bool locked;
    [HideInInspector]
    public bool lockMovementOnly;
    [HideInInspector]
    public bool lockedByDying;
    private CharacterController characterController;
    private float moveSpeed;
    [HideInInspector]
    public bool playerMoving;
    [HideInInspector]
    public bool m_enemySeePlayer;

    [Header("Stamina Settings")]
    public Image m_staminaBar;
    public GameObject m_runArrownImage;
    public float m_stamina = 100;
    public float m_maxStamina = 100;
    [HideInInspector]
    public bool m_unlimitedStamina = false;
    public float m_staminaConsumptionSpeed;
    public float m_staminaRecoverySpeed;
    
    public float baseStaminaRecoverySpeed = 100f;
    bool m_staminaRecovery;
    [HideInInspector]
    public bool m_running;

    [Header("CameraSettings")]
    [Tooltip("Mouse Sensetivity value")]
    public float mouseSensetivity;
    [Tooltip("Main camera transform")]
    public Transform cameraTransform;
    private float clampX;
    private float clampY;

    [Header("Camera Animations")]
    [Tooltip("Camera animation gameobject")]
    public Animation cameraAnimation;
    [Tooltip("Camera hit animation name")]
    public string cameraHitAnimName;
    [Tooltip("Camera idle animation name")]
    public string cameraIdleAnimName;
    [Tooltip("Camera move animation name")]
    public string cameraMoveAnimName;


    [Header("CrouchSettings")]  
    private float lerpSpeed  = 10f;
    [Tooltip("Player character controller normal height")]
    public float normalHeight;
    [Tooltip("Player character controller crouch height")]
    public float crouchHeight;
    [Tooltip("Player camera normal offset")]
    public float cameraNormalOffset;
    [Tooltip("Player camera crouch offset")]
    public float cameraCrouchOffset;
    [Tooltip("Player obstacle layers")]
    public LayerMask obstacleLayers;
    [Tooltip("Clamp camera axis")]
    public Vector2 clampXaxis;
    public Vector2 clampYaxis;
    [HideInInspector]
    public bool crouch = false;


    [Header("Sounds Settings")]
    public AudioSource m_breathAS;
    [Tooltip("Foot steps sounds")]
    public AudioClip[] footSteps;
    public AudioClip dyingSound;
    [HideInInspector]
    public AudioSource AS;

    [Header("Third Person Model Settings")]
    public Animator m_TPS_Player;


    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        clampX = 0f;
        moveSpeed = walkSpeed;
        AS = GetComponent<AudioSource>();
        inventory = GetComponent<Inventory>();

        if (m_runArrownImage == null)
        {
            GameObject runArrows = GameObject.Find("RunArrows");
            if (runArrows != null) m_runArrownImage = runArrows;
        }

        if (m_runArrownImage != null)
        {
            m_runArrownImage.SetActive(m_running);
        }

        if (m_staminaBar == null)
        {
            GameObject runBar = GameObject.Find("RunBar");
            if (runBar != null) m_staminaBar = runBar.GetComponent<Image>();
        }

        if (gameControll == null)
        {
            gameControll = FindObjectOfType<GameControll>();
        }
    }

    private void Update()
    {
        PlayerStates();
        if (!locked && !lockedByDying)
        {
            CameraRotation();
            if (!lockMovementOnly)
            {
                Movement();
                Controll();
                Stamina();
            }
            else
            {
                playerMoving = false;
                m_running = false;
                if (m_runArrownImage != null) m_runArrownImage.SetActive(false);
                if (cameraAnimation != null && !string.IsNullOrEmpty(cameraIdleAnimName))
                {
                    cameraAnimation.Play(cameraIdleAnimName);
                }
            }
        }else
        {
            if (m_TPS_Player != null)
            {
                m_TPS_Player.SetFloat("DirectionY",0, 0.2f, Time.deltaTime);
                m_TPS_Player.SetFloat("DirectionX", 0, 0.2f, Time.deltaTime);
                m_TPS_Player.SetBool("Crouch", crouch);
                m_TPS_Player.SetBool("Run", m_running);
            }
        }
    }

    public void SetRun()
    {
     
        if (!m_running && !m_staminaRecovery)
        {
            m_running = true;
            if (m_runArrownImage != null) m_runArrownImage.SetActive(m_running);

            if (!crouch)
            {
                moveSpeed = runSpeed;
            }
        }else
        {
            m_running = false;
            if (m_runArrownImage != null) m_runArrownImage.SetActive(m_running);

            if (!crouch)
            {
                moveSpeed = walkSpeed;
            }else
            {
                moveSpeed = crouchSpeed;
            }
        }
    }

    private void Stamina()
    {
        if (m_staminaBar != null)
        {
            m_staminaBar.fillAmount = m_stamina / 100f;
        }

        if(m_running && !crouch)
        {
            if (characterController != null && characterController.velocity.magnitude > 3.5f && !m_unlimitedStamina)
            {
                m_stamina -= m_staminaConsumptionSpeed * Time.deltaTime;
                if (m_stamina <= 0 )
                {
                    m_running = false;
                    if (m_runArrownImage != null) m_runArrownImage.SetActive(m_running);
                    m_staminaRecovery = true;
                    if (m_staminaBar != null) m_staminaBar.color = Color.red;
                    if(!crouch)
                    {
                        moveSpeed = walkSpeed;
                    }else
                    {
                        moveSpeed = crouchSpeed;
                    }
                }
            }else
            {
                if (m_stamina < m_maxStamina)
                {
                    m_stamina += m_staminaRecoverySpeed * Time.deltaTime;
                    if(m_stamina >= m_maxStamina)
                    {
                        m_staminaRecovery = false;
                        if (m_staminaBar != null) m_staminaBar.color = Color.green;
                    }
                }
            }
        }else
        {
            if(m_stamina < m_maxStamina)
            {
                m_stamina += m_staminaRecoverySpeed * Time.deltaTime;
                if (m_stamina >= m_maxStamina)
                {
                    if (m_staminaBar != null) m_staminaBar.color = Color.green;
                    m_staminaRecovery = false;
                }
            }
        }
    }

    private void PlayerStates()
    {
        if (m_breathAS == null) return;

        if(m_enemySeePlayer)
        {
            if(m_breathAS.volume < 1)
            {
                m_breathAS.volume += 0.5f * Time.deltaTime;
            }
        }else
        {
            if (m_breathAS.volume > 0)
            {
                m_breathAS.volume -= 0.15f * Time.deltaTime;
            }
        }
    }

    private void Controll()
    {
           
        float newHeight = crouch ? crouchHeight : normalHeight;
        characterController.height = Mathf.Lerp(characterController.height, newHeight, Time.deltaTime * lerpSpeed);

        characterController.center = Vector3.down * (normalHeight - characterController.height) / 2.0f;

        float newCamPos = crouch ? cameraCrouchOffset : cameraNormalOffset;
        Vector3 newPos = new Vector3(cameraTransform.localPosition.x, newCamPos, cameraTransform.localPosition.z);
        cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, newPos, Time.deltaTime *  lerpSpeed);

        if(CrossPlatformInputManager.GetButtonDown("Run"))
        {
            SetRun();
        }

        if (CrossPlatformInputManager.GetButtonDown("Crouch"))
        {
            SetCrouch();
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftControl))
        {
            SetCrouch();
        }
#endif

    }

    public void CatchPlayer(int state)
    {
        if (state == 1)
        {
            if (gameControll != null) gameControll.ResetPlayerStates();
            if (m_breathAS != null && m_breathAS.gameObject != null) m_breathAS.gameObject.SetActive(false);
            StopAllCoroutines();
            locked = true;
            lockedByDying = true;
            if (characterController != null) characterController.height = normalHeight;
            if (cameraTransform != null) cameraTransform.localPosition = new Vector3(0f, cameraNormalOffset, 0f);
            crouch = false;
            moveSpeed = walkSpeed;
        }

        if(state == 2)
        {
            if (dyingSound && AS != null)
            {
                AS.PlayOneShot(dyingSound);
            }
            if (gameControll != null) gameControll.ScreenFade(2);
        }


    }

    private void Movement()
    {
        float rawX = CrossPlatformInputManager.GetAxis("Horizontal");
        float rawY = CrossPlatformInputManager.GetAxis("Vertical");

#if UNITY_EDITOR || UNITY_STANDALONE
        // Kontrol keyboard penuh di Unity Editor & Desktop (WASD / Panah + Shift Lari) meski Build Target Android (MOBILE_INPUT)
        if (Mathf.Approximately(rawX, 0f) && Mathf.Approximately(rawY, 0f))
        {
            float kbX = 0f;
            float kbY = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kbX -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kbX += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) kbY -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) kbY += 1f;

            if (Mathf.Approximately(kbX, 0f) && Mathf.Approximately(kbY, 0f))
            {
                kbX = Input.GetAxisRaw("Horizontal");
                kbY = Input.GetAxisRaw("Vertical");
            }
            rawX = kbX;
            rawY = kbY;
        }
        if (Input.GetKeyDown(KeyCode.LeftShift) && !m_running)
        {
            SetRun();
        }
        else if (Input.GetKeyUp(KeyCode.LeftShift) && m_running)
        {
            SetRun();
        }
#endif

        float inputX = rawX * moveSpeed;
        float inputY = rawY * moveSpeed;

        Vector3 forvardMove = transform.forward * inputY;
        Vector3 sideMove = transform.right * inputX;
        characterController.SimpleMove(forvardMove + sideMove);



        if (m_TPS_Player != null)
        {
            m_TPS_Player.SetFloat("DirectionY", inputX, 0.2f, Time.deltaTime);
            m_TPS_Player.SetFloat("DirectionX", inputY, 0.2f, Time.deltaTime);
            m_TPS_Player.SetBool("Crouch", crouch);
            m_TPS_Player.SetBool("Run", m_running);
        }

        if (characterController != null && characterController.velocity.magnitude > 0.5f)
        {
            playerMoving = true;
            if (cameraAnimation != null && !string.IsNullOrEmpty(cameraMoveAnimName))
            {
                cameraAnimation.Play(cameraMoveAnimName);
                if (cameraAnimation[cameraMoveAnimName] != null)
                    cameraAnimation[cameraMoveAnimName].speed = characterController.velocity.magnitude / 3;       
            }
        }
        else
        {
            playerMoving = false;
            if (cameraAnimation != null && !string.IsNullOrEmpty(cameraIdleAnimName))
            {
                cameraAnimation.Play(cameraIdleAnimName);         
            }
        }


    }

    private void CameraRotation()
    {
        float mouseX = CrossPlatformInputManager.GetAxis("Mouse X") * (mouseSensetivity * 2) * Time.deltaTime;
        float mouseY = CrossPlatformInputManager.GetAxis("Mouse Y") * (mouseSensetivity * 2) * Time.deltaTime;

#if UNITY_EDITOR || UNITY_STANDALONE
        // Kontrol kamera di Unity Editor & Desktop:
        // 1. Q / E di keyboard untuk putar kiri-kanan
        // 2. Gerakkan cursor / touchpad langsung di dalam Game View (atau tahan klik) untuk lihat sekitar 360°
        if (Mathf.Approximately(mouseX, 0f) && Mathf.Approximately(mouseY, 0f))
        {
            float keyTurn = 0f;
            if (Input.GetKey(KeyCode.Q)) keyTurn -= 1f;
            if (Input.GetKey(KeyCode.E)) keyTurn += 1f;
            if (!Mathf.Approximately(keyTurn, 0f))
            {
                mouseX = keyTurn * 70f * Time.deltaTime;
            }
            else
            {
                Vector3 mp = Input.mousePosition;
                bool cursorInGameView = mp.x >= 0f && mp.x <= Screen.width && mp.y >= 0f && mp.y <= Screen.height;
                if (cursorInGameView || Cursor.lockState == CursorLockMode.Locked)
                {
                    float rawMX = Input.GetAxis("Mouse X");
                    float rawMY = Input.GetAxis("Mouse Y");
                    if (!Mathf.Approximately(rawMX, 0f) || !Mathf.Approximately(rawMY, 0f))
                    {
                        float sens = Mathf.Clamp(mouseSensetivity * 0.018f, 0.6f, 6.0f);
                        mouseX = rawMX * sens;
                        mouseY = rawMY * sens;
                    }
                }
            }
        }
#endif

        // Fallback swipe layar untuk Mobile saat duduk (lockMovementOnly) ketika MobileController disembunyikan
        if (lockMovementOnly && Mathf.Approximately(mouseX, 0f) && Mathf.Approximately(mouseY, 0f) && Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Moved)
                {
                    if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId))
                        continue;

                    float touchSens = Mathf.Clamp(mouseSensetivity * 0.0018f, 0.08f, 0.6f);
                    mouseX = t.deltaPosition.x * touchSens;
                    mouseY = t.deltaPosition.y * touchSens;
                    break;
                }
            }
        }

        clampX += mouseY;
        clampY += mouseX;

        if (clampX > clampXaxis.y)
        {
            clampX = clampXaxis.y;
            mouseY = 0.0f;
            ClampXAxis(clampXaxis.x);
        }
        else if (clampX < clampXaxis.x)
        {
            clampX = clampXaxis.x;
            mouseY = 0.0f;
            ClampXAxis(clampXaxis.y);
        }

        if (m_TPS_Player != null) m_TPS_Player.SetFloat("SpineAngle", clampX * 1.3f, 0.2f, Time.deltaTime);
        cameraTransform.Rotate(Vector3.left * mouseY);
        transform.Rotate(Vector3.up * mouseX);
    }

    private void ClampXAxis(float value)
    {
        Vector3 camEuler = cameraTransform.eulerAngles;
        camEuler.x = value;
        cameraTransform.eulerAngles = camEuler;
    }

    private void ClampYAxis(float value)
    {
        Vector3 camEuler = transform.eulerAngles;
        camEuler.y = value;
        transform.eulerAngles = camEuler;
    }

    public void SetCrouch()
    {
        
            if (!crouch)
            {
                crouch = true;
                moveSpeed = crouchSpeed;
            }
            else
            {
                if (CheckDistance() > normalHeight)
                {
                    crouch = false;
                    if (!m_running)
                    {
                        moveSpeed = walkSpeed;
                    } else
                    {
                        moveSpeed = runSpeed;
                    }
                }
            }
        
    }

    private float CheckDistance()
    {
        Vector3 pos = transform.position + characterController.center - new Vector3(0, characterController.height / 2, 0);
        RaycastHit hit;
        if (Physics.SphereCast(pos, characterController.radius, transform.up, out hit, 10, obstacleLayers))
        {
            return hit.distance;
        }
        else
            return 3;
    }

    public void FootStepPlay()
    {
        int r = Random.Range(1, footSteps.Length);
        AS.volume = moveSpeed / 6;
        AS.PlayOneShot(footSteps[r]);
    }


}



