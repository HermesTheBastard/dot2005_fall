using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;
    public float jumpForce = 12f;
    public Transform groundCheck;
    public float checkRadius = 0.2f;
    public LayerMask groundLayer;
    public float fallThresholdY = -14f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sr;
    private float moveInput;
    private bool isGrounded;
    private Vector3 spawnPosition;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
        spawnPosition = transform.position;
    }

    void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");

        // Zeminde mi kontrolü
        if (groundCheck != null)
        {
            isGrounded = Physics2D.OverlapCircle(groundCheck.position, checkRadius, groundLayer);
        }

        // Sola/sağa aynalama
        if (sr != null)
        {
            if (moveInput > 0) sr.flipX = false;
            else if (moveInput < 0) sr.flipX = true;
        }

        // Zıplama (sadece yerdeyken)
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        // Boşluğa düşerse başlangıç noktasına dön
        if (transform.position.y < fallThresholdY)
        {
            transform.position = spawnPosition;
            rb.linearVelocity = Vector2.zero;
        }

        // Animasyonlar
        if (anim != null)
        {
            anim.SetBool("isWalking", moveInput != 0 && isGrounded);
            anim.SetBool("isJumping", !isGrounded);
        }
    }

    void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(moveInput * moveSpeed, rb.linearVelocity.y);
    }
}