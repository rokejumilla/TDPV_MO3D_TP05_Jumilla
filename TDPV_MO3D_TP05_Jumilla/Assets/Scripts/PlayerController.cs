using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(Collider))]
public class PlayerController : MonoBehaviour
{
    public float speed = 5f;
    public float jumpForce = 6f;
    private Rigidbody rb;
    private Collider col;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
    }

    void Update()
    {
        float h = Input.GetAxis("Horizontal"); // a/d y flechas
        Vector3 v = rb.linearVelocity;
        rb.linearVelocity = new Vector3(h * speed, v.y, 0f);

        if (Input.GetButtonDown("Jump") && IsGrounded())
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    bool IsGrounded()
    {
        float dist = col.bounds.extents.y + 0.05f;
        return Physics.Raycast(transform.position, Vector3.down, dist);
    }
}
