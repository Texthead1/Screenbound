using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityRawInput;
using static Screenbound;

/* TODO:
CheckControlPrevention();
CheckSpindash() - temp implementation
CheckTransformSuper() - situational
CheckUnderwater() - situational

-Repair the code
-Ceiling check for init jump
-CheckPlayerState(); might still need a little more
-Add rotational modes - THIS
-Fixes
-Control lock actually locking controls
-Push sensors run before the ground sensors, so they can be too low/high in relation to where the player will end up.
Should we run the ground sensors temporarily with the x and y velocities added to the positions to offset the push sensors?
-Sensor alignment fixes/changes
-Add abilities, Peel-Out, Dropdash etc...
*/

public struct PhysicsTable
{
    public int Acceleration { get; }
    public int Deceleration { get; }
    public int TopSpeed { get; }
    public int Brakes { get; }
    public int RollDecel { get; }
    public int RollBrakes { get; }
    public int SlopeFactor { get; }
    public int RollSlopeFactorUp { get; }
    public int RollSlopeFactorDown { get; }
    public int JumpForce { get; }
    public int AirAccel { get; }
    public int Gravity { get; }

    public PhysicsTable(int acceleration, int deceleration, int topSpeed, int brakes, int rollDecel, int rollBrakes, int slopeFactor, int rollSlopeFactorUp, int rollSlopeFactorDown, int jumpForce, int gravity, int airAccel)
    {
        Acceleration = acceleration;
        Deceleration = deceleration;
        TopSpeed = topSpeed;
        Brakes = brakes;
        RollDecel = rollDecel;
        RollBrakes = rollBrakes;
        SlopeFactor = slopeFactor;
        RollSlopeFactorUp = rollSlopeFactorUp;
        RollSlopeFactorDown = rollSlopeFactorDown;
        JumpForce = jumpForce;
        Gravity = gravity;
        AirAccel = airAccel;
    }
}

public class Player : ScreenObject
{
    public PhysicsTable GroundPhysics { get; } = new PhysicsTable
    (
        acceleration: 12,
        deceleration: 12,
        topSpeed: 1536,
        brakes: 128,
        rollDecel: 6,
        rollBrakes: 32,
        slopeFactor: 32,
        rollSlopeFactorUp: 20,
        rollSlopeFactorDown: 80,
        jumpForce: 1664,
        airAccel: 24,
        gravity: 56
    );

    public Vector2Int standRadius = new Vector2Int(9, 19);
    public Vector2Int rollingRadius = new Vector2Int(7, 14);

    public Vector2Int offset;

    public PhysicsTable Physics;
                                            // temp vars for feedback
    public bool rolling, jumping, crouching, spindashing, dropdashing, peelouting;

    public bool CDYSpeedLimit;

    public ushort controlLock;

    public CollisionMode[] groundMode;

    int tileLayer;

    public enum BalanceType
    {
        None = 0,
        Left,
        Right,
        FarLeft,
        FarRight,
        InverseLeft,
        InverseRight
    }

    // temp
    [SerializeField]
    private BalanceType balancing;

    public bool lookingUp;



    // Controls
    bool up, down, left, right, jump, action;
    bool upPressed, downPressed, leftPressed, rightPressed, jumpPressed, actionPressed;

    void Awake()
    {
        base.Awake();
        tileLayer = LayerMask.GetMask("Solid Tiles") | LayerMask.GetMask("Screen Windows");
        groundMode = new CollisionMode[2];
    }

    void Start()
    {
        Physics = GroundPhysics;
    }

    void UpdateControls()
    {
        up = GetKeyDown(RawKey.Up);
        down = GetKeyDown(RawKey.Down); 
        left = GetKeyDown(RawKey.Left);
        right = GetKeyDown(RawKey.Right);
        jump = GetKeyDown(RawKey.Space);
        action = GetKeyDown(RawKey.Z);

        upPressed = GetKeyPressed(RawKey.Up);
        downPressed = GetKeyPressed(RawKey.Down); 
        leftPressed = GetKeyPressed(RawKey.Left);
        rightPressed = GetKeyPressed(RawKey.Right);
        jumpPressed = GetKeyPressed(RawKey.Space);
        actionPressed = GetKeyPressed(RawKey.Z);
    }

    void CheckControlPrevention()
    {
    }

    void CheckSpindash()
    {
        if (down && jumpPressed && crouching && !spindashing)
        {
            spindashing = true;
        }

        if (spindashing)
        {
            if (!down)
                ReleaseSpindash();
        }

        void ReleaseSpindash()
        {
            spindashing = false;
            rolling = true;
            groundSpeed = ScreenMath.DecimalToSubpixels(Direction * 6);
        }
    }

    void AdjustGroundSpeed()
    {
        if (groundSpeed == 0 || groundMode[0] == CollisionMode.Ceiling) return;

        if (rolling)
        {
            if (Mathf.Sign(groundSpeed) == Mathf.Sign(ScreenMath.Sin(angle)))
                ApplySlopeFactor(Physics.RollSlopeFactorDown);
            else
                ApplySlopeFactor(Physics.RollSlopeFactorUp);
            
            return;
        }

        ApplySlopeFactor(Physics.SlopeFactor);

        void ApplySlopeFactor(int slopefactor) => groundSpeed += (int)(slopefactor * (ScreenMath.Sin(angle) / 256f));
    }

    bool CheckJump()
    {
        if (GetKeyPressed(RawKey.Space) && !spindashing)
        {
            grounded = false;
            jumping = true;
            rolling = true;
            velocity.x += (int)(Physics.JumpForce * (ScreenMath.Sin(angle) / 256f));
            velocity.y -= (int)(Physics.JumpForce * (ScreenMath.Cos(angle) / 256f));
            angle = 0;
            rotation = 0;
            return true;
        }
        return false;
    }

    void CheckPlayerState()
    {
        if (groundSpeed == 0)
        {
            SensorReturnData SensorA = new Sensor(transform.position + new Vector3(-radius.x, -radius.y) + new Vector3(0.45f, -0.45f), SensorDirection.Down, tileLayer).Check();
            SensorReturnData SensorB = new Sensor(transform.position + new Vector3(radius.x, -radius.y) + new Vector3(0.45f, -0.45f), SensorDirection.Down, tileLayer).Check();

            // Prevents setting any values if the player is set to be grounded whilst there is no floor, e.g. in the editor
            if (SensorA.Distance == 32 && SensorB.Distance == 32)
                return;

            // Leftwards
            if (SensorA.Distance == 32)
            {
                Sensor BalanceSensor = new Sensor(transform.position + new Vector3(0, -radius.y) + new Vector3(0.45f, -0.45f), SensorDirection.Down, tileLayer);

                // No ground to the side or beneath Sonic, so he should flail
                if (BalanceSensor.Check().Distance == 32)
                {
                    // Shift position to check if far out on ledge
                    //BalanceSensor.Position += new Vector2(6, 0);
                    // Shifting doesn't work? Let's make a new sensor instead then

                    if (new Sensor(transform.position + new Vector3(6, -radius.y) +new Vector3(0.45f, -0.45f),
                        SensorDirection.Down, tileLayer).Check().Distance == 32)
                    {
                        balancing = BalanceType.FarLeft;
                        facingRight = false;
                    }
                    else
                        balancing = !facingRight ? BalanceType.Left : BalanceType.InverseLeft;
                }
            }
            // Rightwards
            else if (SensorB.Distance == 32)
            {
                Sensor BalanceSensor = new Sensor(transform.position + new Vector3(0, -radius.y) + new Vector3(0.45f, -0.45f), SensorDirection.Down, tileLayer);

                // No ground to the side or beneath Sonic, so he should flail
                if (BalanceSensor.Check().Distance == 32)
                {
                    // Shift position to check if far out on ledge
                    //BalanceSensor.Position -= new Vector2(6, 0);

                    if (new Sensor(transform.position + new Vector3(-6, -radius.y) +new Vector3(0.45f, -0.45f),
                        SensorDirection.Down, tileLayer).Check().Distance == 32)
                    {
                        balancing = BalanceType.FarRight;
                        facingRight = true;
                    }
                    else
                        balancing = facingRight ? BalanceType.Right : BalanceType.InverseRight;
                }
            }

            if (up == down)
            {
                lookingUp = crouching = false;
            }
            else if (up)
            {
                lookingUp = true;
                crouching = false;
            }
            else if (balancing == BalanceType.None)
            {
                crouching = true;
                lookingUp = false;
            }
        }
        else
            balancing = BalanceType.None;         

        Debug.DrawLine(transform.position + new Vector3(0, -radius.y) + new Vector3(0.45f, -0.45f), transform.position + new Vector3(0.45f, 0.45f), Color.white);

        int offset = Direction * -6;
        
        Debug.DrawLine(transform.position + new Vector3(offset, -radius.y) + new Vector3(0.45f, -0.45f), transform.position + new Vector3(offset, 0) + new Vector3(0.45f, 0.45f), Color.grey);
    }

    void PushSensors()
    {
        // change to angle later
        groundMode[1] = rotation switch
        {
            >= 225 or <= 31 => CollisionMode.Floor,
            >= 160 => CollisionMode.RWall,
            >= 97 => CollisionMode.Ceiling,
            _ => CollisionMode.LWall,
        };

        // Is this necessary? I don't know if it is
        //if (angle > 64 && angle < 192 && angle % 64 != 0)
        //    return;

        // The guide says to calculate x and y velocities right as the player is about to move, however it also says to influence
        // the x velocity if the push sensor digs into a wall, which would become discarded whilst we are on the ground.
        // So this will be calculated here, the groundSpeed isn't modified later this frame anyways so the same results occur
        // IF this does change, remember this
        if (grounded)
        {
            velocity.x = (int)(groundSpeed * (ScreenMath.Cos(angle) / 256f));
            velocity.y = (int)(groundSpeed * (ScreenMath.Sin(angle) / 256f));
        }

        int offset = /*angle == 0 ? 8 : 0;*/ 8;

        Vector2Int vel = grounded ? new Vector2Int((int)(groundSpeed * (ScreenMath.Cos(angle) / 256f)), (int)(groundSpeed * (ScreenMath.Sin(angle) / 256f))) : velocity;
        Vector3 pos = new Vector3(ScreenMath.SubpixelsToUnits(position.x + vel.x), ScreenMath.AdjustY(ScreenMath.SubpixelsToUnits(position.y + vel.y)));
        
        // Do the rotate thing
        SensorReturnData SensorE;
        SensorReturnData SensorF;
        int distanceA;
        int distanceB;

        switch (groundMode[1])
        {
            case CollisionMode.Floor:
                SensorE = new Sensor(pos + new Vector3(-pushRadius, -offset) + new Vector3(0.45f, 0.45f), SensorDirection.Left, tileLayer).Check();
                SensorF = new Sensor(pos + new Vector3(pushRadius, -offset) + new Vector3(0.45f, 0.45f), SensorDirection.Right, tileLayer).Check();
                distanceA = SensorE.Distance;
                distanceB = SensorF.Distance;

                if (distanceA < 0)
                {
                    if (groundSpeed < 0)
                        groundSpeed = 0;

                    velocity.x -= ScreenMath.DecimalToSubpixels(distanceA);
                }

                if (distanceB < 0)
                {
                    if (groundSpeed > 0)
                        groundSpeed = 0;
                    
                    velocity.x += ScreenMath.DecimalToSubpixels(distanceB);
                }
                Debug.DrawLine(pos + new Vector3(-pushRadius, -offset) + new Vector3(0.45f, 0.45f), pos + new Vector3(0, -offset) + new Vector3(-0.45f, 0.45f), Color.magenta);
                Debug.DrawLine(pos + new Vector3(pushRadius, -offset) + new Vector3(0.55f, 0.45f), pos + new Vector3(0, -offset) + new Vector3(1.45f, 0.45f), Color.red);
                break;

            case CollisionMode.RWall:
                SensorE = new Sensor(pos + new Vector3(offset, -pushRadius) + new Vector3(0.45f, 0.45f), SensorDirection.Down, tileLayer).Check();
                SensorF = new Sensor(pos + new Vector3(offset, pushRadius) + new Vector3(0.45f, 0.45f), SensorDirection.Up, tileLayer).Check();
                distanceA = SensorE.Distance;
                distanceB = SensorF.Distance;

                if (distanceA < 0)
                {
                    if (groundSpeed < 0)
                        groundSpeed = 0;

                    velocity.y += ScreenMath.DecimalToSubpixels(distanceA);
                }

                if (distanceB < 0)
                {
                    if (groundSpeed > 0)
                        groundSpeed = 0;
                    
                    velocity.y -= ScreenMath.DecimalToSubpixels(distanceB);
                }
                Debug.DrawLine(pos + new Vector3(offset, -pushRadius) + new Vector3(0.45f, 0.45f), pos + new Vector3(offset, 0) + new Vector3(0.45f, -0.45f), Color.magenta);
                Debug.DrawLine(pos + new Vector3(offset, pushRadius) + new Vector3(0.45f, 0.55f), pos + new Vector3(offset, 0) + new Vector3(0.45f, 1.45f), Color.red);
                break;
            
            case CollisionMode.Ceiling:
                SensorE = new Sensor(pos + new Vector3(pushRadius, offset) + new Vector3(0.45f, 0.45f), SensorDirection.Right, tileLayer).Check();
                SensorF = new Sensor(pos + new Vector3(-pushRadius, offset) + new Vector3(0.45f, 0.45f), SensorDirection.Left, tileLayer).Check();
                distanceA = SensorE.Distance;
                distanceB = SensorF.Distance;

                if (distanceA < 0)
                {
                    if (groundSpeed < 0)
                        groundSpeed = 0;

                    velocity.x += ScreenMath.DecimalToSubpixels(distanceA);
                }

                if (distanceB < 0)
                {
                    if (groundSpeed > 0)
                        groundSpeed = 0;
                    
                    velocity.x -= ScreenMath.DecimalToSubpixels(distanceB);
                }
                Debug.DrawLine(pos + new Vector3(pushRadius, offset) + new Vector3(0.55f, 0.45f), pos + new Vector3(0, offset) + new Vector3(1.45f, 0.45f), Color.magenta);
                Debug.DrawLine(pos + new Vector3(-pushRadius, offset) + new Vector3(0.45f, 0.45f), pos + new Vector3(0, offset) + new Vector3(-0.45f, 0.45f), Color.red);
                break;
            
            case CollisionMode.LWall:
            default: // Prevent CS0170 Error
                SensorE = new Sensor(pos + new Vector3(-offset, pushRadius) + new Vector3(0.45f, 0.45f), SensorDirection.Up, tileLayer).Check();
                SensorF = new Sensor(pos + new Vector3(-offset, -pushRadius) + new Vector3(0.45f, 0.45f), SensorDirection.Down, tileLayer).Check();
                distanceA = SensorE.Distance;
                distanceB = SensorF.Distance;

                if (distanceA < 0)
                {
                    if (groundSpeed < 0)
                        groundSpeed = 0;

                    velocity.y -= ScreenMath.DecimalToSubpixels(distanceA);
                }

                if (distanceB < 0)
                {
                    if (groundSpeed > 0)
                        groundSpeed = 0;
                    
                    velocity.y += ScreenMath.DecimalToSubpixels(distanceB);
                }
                Debug.DrawLine(pos + new Vector3(-offset, pushRadius) + new Vector3(0.45f, 0.55f), pos + new Vector3(-offset, 0) + new Vector3(0.45f, 1.45f), Color.magenta);
                Debug.DrawLine(pos + new Vector3(-offset, -pushRadius) + new Vector3(0.45f, 0.45f), pos + new Vector3(-offset, 0) + new Vector3(0.45f, -0.45f), Color.red);
                break;
        }
    }

    void CheckRoll()
    {
        if (GetKeyDown(RawKey.Down) && Mathf.Abs(groundSpeed) >= 128)
            rolling = true;
    }

    void MovePlayer()
    {
        position += velocity;

        SetScreenPosition(ScreenMath.SubpixelsToUnits(position.x), ScreenMath.SubpixelsToUnits(position.y));
    }

    // Ground sensors A and B while grounded code
    void GroundSensors()
    {
        // change to angle later
        groundMode[0] = rotation switch
        {
            >= 224 or <= 32 => CollisionMode.Floor,
            >= 161 => CollisionMode.RWall,
            >= 96 => CollisionMode.Ceiling,
            _ => CollisionMode.LWall,
        };

        // Do the rotate thing
        SensorReturnData SensorA;
        SensorReturnData SensorB;
        int distanceA;
        int distanceB;
        int winningDistance;
        byte foundAngle;

        switch (groundMode[0])
        {
            case CollisionMode.Floor:
                SensorA = new Sensor(transform.position + new Vector3(-radius.x, -radius.y) + new Vector3(0.45f, -0.45f), SensorDirection.Down, tileLayer).Check();
                SensorB = new Sensor(transform.position + new Vector3(radius.x, -radius.y) + new Vector3(0.45f, -0.45f), SensorDirection.Down, tileLayer).Check();
                distanceA = SensorA.Distance;
                distanceB = SensorB.Distance;

                if (distanceB < distanceA)
                {
                    winningDistance = distanceB;
                    foundAngle = SensorB.Angle;
                }
                else
                {
                    winningDistance = distanceA;
                    foundAngle = SensorA.Angle;
                }

                if (winningDistance > Mathf.Min(Mathf.Abs(velocity.x) + 4, 14))
                {
                    grounded = false;
                }
                else
                {
                    position.y += ScreenMath.DecimalToSubpixels(winningDistance);
                    transform.position -= new Vector3(0, winningDistance);
                    grounded = true;
                    angle = (byte)(foundAngle == 0xFF || (128 - Mathf.Abs(Mathf.Abs(angle - foundAngle) - 128) > 0x20) ? Mathf.RoundToInt(angle / 64f) % 4 * 90 : foundAngle);
                }

                Debug.DrawLine(transform.position + new Vector3(-radius.x, -radius.y) + new Vector3(0.45f, -0.45f), transform.position + new Vector3(-radius.x, 0) + new Vector3(0.45f, -0.45f), Color.green);
                Debug.DrawLine(transform.position + new Vector3(radius.x, -radius.y) + new Vector3(0.45f, -0.45f), transform.position + new Vector3(radius.x, 0) + new Vector3(0.45f, -0.45f), Color.cyan);
                break;

            case CollisionMode.RWall:
                SensorA = new Sensor(transform.position + new Vector3(radius.y, -radius.x) + new Vector3(0.45f, 0.45f), SensorDirection.Right, tileLayer).Check();
                SensorB = new Sensor(transform.position + new Vector3(radius.y, radius.x) + new Vector3(0.45f, 0.45f), SensorDirection.Right, tileLayer).Check();
                distanceA = SensorA.Distance;
                distanceB = SensorB.Distance;

                if (distanceB < distanceA)
                {
                    winningDistance = distanceB;
                    foundAngle = SensorB.Angle;
                }
                else
                {
                    winningDistance = distanceA;
                    foundAngle = SensorA.Angle;
                }

                if (winningDistance > Mathf.Min(Mathf.Abs(velocity.y) + 4, 14))
                {
                    grounded = false;
                }
                else
                {
                    position.x += ScreenMath.DecimalToSubpixels(winningDistance);
                    transform.position += new Vector3(winningDistance, 0);
                    grounded = true;
                    angle = (byte)(foundAngle == 0xFF || (128 - Mathf.Abs(Mathf.Abs(angle - foundAngle) - 128) > 0x20) ? Mathf.RoundToInt(angle / 64f) % 4 * 90 : foundAngle);
                }
                Debug.DrawLine(transform.position + new Vector3(radius.y, -radius.x) + new Vector3(0.55f, 0.45f), transform.position + new Vector3(0, -radius.x) + new Vector3(1.45f, 0.45f), Color.green);
                Debug.DrawLine(transform.position + new Vector3(radius.y, radius.x) + new Vector3(0.55f, 0.45f), transform.position + new Vector3(0, radius.x) + new Vector3(1.45f, 0.45f), Color.cyan);
                break;
            
            case CollisionMode.Ceiling:
                SensorA = new Sensor(transform.position + new Vector3(radius.x, radius.y) + new Vector3(0.45f, 0.45f), SensorDirection.Up, tileLayer).Check();
                SensorB = new Sensor(transform.position + new Vector3(-radius.x, radius.y) + new Vector3(0.45f, 0.45f), SensorDirection.Up, tileLayer).Check();
                distanceA = SensorA.Distance;
                distanceB = SensorB.Distance;

                if (distanceB < distanceA)
                {
                    winningDistance = distanceB;
                    foundAngle = SensorB.Angle;
                }
                else
                {
                    winningDistance = distanceA;
                    foundAngle = SensorA.Angle;
                }

                if (winningDistance > Mathf.Min(Mathf.Abs(velocity.x) + 4, 14))
                {
                    grounded = false;
                }
                else
                {
                    position.y -= ScreenMath.DecimalToSubpixels(winningDistance);
                    transform.position += new Vector3(0, winningDistance);
                    grounded = true;
                    angle = (byte)(foundAngle == 0xFF || (128 - Mathf.Abs(Mathf.Abs(angle - foundAngle) - 128) > 0x20) ? Mathf.RoundToInt(angle / 64f) % 4 * 90 : foundAngle);
                }
                Debug.DrawLine(transform.position + new Vector3(radius.x, radius.y) + new Vector3(0.45f, 0.45f), transform.position + new Vector3(radius.x, 0) + new Vector3(0.45f, 1.45f), Color.green);
                Debug.DrawLine(transform.position + new Vector3(-radius.x, radius.y) + new Vector3(0.45f, 0.45f), transform.position + new Vector3(-radius.x, 0) + new Vector3(0.45f, 1.45f), Color.cyan);
                break;
            
            case CollisionMode.LWall:
            default: // Prevent CS0170 Error
                SensorA = new Sensor(transform.position + new Vector3(-radius.y, radius.x) + new Vector3(-0.45f, 0.45f), SensorDirection.Left, tileLayer).Check();
                SensorB = new Sensor(transform.position + new Vector3(-radius.y, -radius.x) + new Vector3(-0.45f, 0.45f), SensorDirection.Left, tileLayer).Check();
                distanceA = SensorA.Distance;
                distanceB = SensorB.Distance;

                if (distanceB < distanceA)
                {
                    winningDistance = distanceB;
                    foundAngle = SensorB.Angle;
                }
                else
                {
                    winningDistance = distanceA;
                    foundAngle = SensorA.Angle;
                }

                if (winningDistance > Mathf.Min(Mathf.Abs(velocity.y) + 4, 14))
                {
                    grounded = false;
                }
                else
                {
                    position.x -= ScreenMath.DecimalToSubpixels(winningDistance);
                    transform.position -= new Vector3(winningDistance, 0);
                    grounded = true;
                    angle = (byte)(foundAngle == 0xFF || (128 - Mathf.Abs(Mathf.Abs(angle - foundAngle) - 128) > 0x20) ? Mathf.RoundToInt(angle / 64f) % 4 * 90 : foundAngle);
                }
                Debug.DrawLine(transform.position + new Vector3(-radius.y, radius.x) + new Vector3(-0.45f, 0.45f), transform.position + new Vector3(0, radius.x) + new Vector3(-0.45f, 0.45f), Color.green);
                Debug.DrawLine(transform.position + new Vector3(-radius.y, -radius.x) + new Vector3(-0.45f, 0.45f), transform.position + new Vector3(0, -radius.x) + new Vector3(-0.45f, 0.45f), Color.cyan);
                break;
        }
    }

    void CheckAngleSlipping()
    {
        if (controlLock != 0)
        {
            controlLock--;
            return;
        }

        if (angle <= 223 && angle >= 32)
        {
            if (Mathf.Abs(groundSpeed) < 640)
            {
                grounded = false;
                groundSpeed = 0;
                controlLock = 30;
            }
        }
    }

    void CheckVariableJumpHeight()
    {
        if (jumping && velocity.y < -1024 && !GetKeyDown(RawKey.Space))
            velocity.y = -1024;
    }

    void CheckTransformSuper()
    {

    }

    void AirDrag()
    {
        if (velocity.y < 0 && velocity.y > -1024)
            velocity.x -= (int)(velocity.x / 0.125f) / 256;
    }

    void AddGravity()
    {
        if (!grounded)
            velocity.y += Physics.Gravity;
    }

    void CheckUnderwater()
    {

    }

    void RotateToZero()
    {
        switch (rotation)
        {
            case < 128:
                rotation = (byte)Mathf.Max(rotation - 2, 0);
                break;
            
            case > 128:
                if (rotation >= 254)
                {
                    rotation = 0;
                    break;
                }
                rotation += 2;
                break;
            
            case 128:
                rotation += (byte)(2 * Direction);
                break;
        }
    }

    // All sensors while airborne
    void AirSensors()
    {
        // Sensors E and F first, then the rest
        Sensor _SensorE = new Sensor(transform.position + new Vector3(-pushRadius, 0) + new Vector3(0.45f, 0.45f), SensorDirection.Left, tileLayer);
        SensorReturnData SensorE = _SensorE.Check();
        Sensor _SensorF = new Sensor(transform.position + new Vector3(pushRadius, 0) + new Vector3(0.45f, 0.45f), SensorDirection.Right, tileLayer);
        SensorReturnData SensorF = _SensorF.Check();
        
        int distanceE = SensorE.Distance;
        int distanceF = SensorF.Distance;

        if (distanceE < 0)
        {
            if (velocity.x < 0)
                velocity.x = 0;

            position.x -= ScreenMath.DecimalToSubpixels(distanceE);
            transform.position -= new Vector3(distanceE, 0);
        }

        if (distanceF < 0)
        {
            if (velocity.x > 0)
                velocity.x = 0;

            position.x += ScreenMath.DecimalToSubpixels(distanceF);
            transform.position += new Vector3(distanceF, 0);
        }

        Debug.DrawLine(transform.position + new Vector3(-pushRadius, 0) + new Vector3(0.45f, 0.45f), transform.position + new Vector3(-0.45f, 0.45f), Color.magenta);
        Debug.DrawLine(transform.position + new Vector3(pushRadius, 0) + new Vector3(0.55f, 0.45f), transform.position + new Vector3(1.45f, 0.45f), Color.red);

        // Sensors A and B while airborne
        Sensor _SensorA = new Sensor(transform.position + new Vector3(-radius.x, -radius.y) + new Vector3(0.45f, -0.45f), SensorDirection.Down, tileLayer);
        SensorReturnData SensorA = _SensorA.Check();
        //_SensorA.CheckScreenWindows(transform.position, radius);
        Sensor _SensorB = new Sensor(transform.position + new Vector3(radius.x, -radius.y) + new Vector3(0.45f, -0.45f), SensorDirection.Down, tileLayer);
        SensorReturnData SensorB = _SensorB.Check();
        
        int distanceA = SensorA.Distance;
        int distanceB = SensorB.Distance;

        int winningDistance;
        byte foundAngle;
        
        if (distanceB < distanceA)
        {
            winningDistance = distanceB;
            foundAngle = SensorB.Angle;
        }
        else
        {
            winningDistance = distanceA;
            foundAngle = SensorA.Angle;
        }
        
        if (winningDistance >= 0)
            goto ceiling;
        
        bool landed = false;

        if (velocity.y > Mathf.Abs(velocity.x))
        {
            // Mostly down
            if (distanceA >= -(velocity.y + 8) || distanceB >= -(velocity.y + 8))
                landed = true;
        }
        else
        {
            // Mostly left/right
            if (velocity.y >= 0)
                landed = true;
        }

        if (landed)
        {
            position.y += ScreenMath.DecimalToSubpixels(winningDistance);
            transform.position -= new Vector3(0, winningDistance);
            grounded = true;
            rolling = false;

            angle = (byte)(foundAngle == 0xFF ? Mathf.RoundToInt(angle / 64f) % 4 * 90 : foundAngle);

            if (angle <= 15 || angle >= 240)
                groundSpeed = velocity.x;
            else
            {
                float influence = 1;

                if (angle <= 31 || angle >= 224)
                    influence = 0.5f;
                
                if (Mathf.Abs(velocity.x) >= velocity.y)
                    groundSpeed = velocity.x;
                else
                    groundSpeed = (int)(velocity.y * influence * Mathf.Sign(ScreenMath.Sin(angle)));
            }
            velocity.y = 0;
        }
        
        ceiling:
    
        Sensor _SensorC = new Sensor(transform.position + new Vector3(-radius.x, radius.y) + new Vector3(0.45f, 0.45f), SensorDirection.Up, tileLayer);
        SensorReturnData SensorC = _SensorC.Check();
        //_SensorC.CheckScreenWindows(transform.position, radius);
        Sensor _SensorD = new Sensor(transform.position + new Vector3(radius.x, radius.y) + new Vector3(0.45f, 0.45f), SensorDirection.Up, tileLayer);
        SensorReturnData SensorD = _SensorD.Check();
        
        
        int distanceC = SensorC.Distance;
        int distanceD = SensorD.Distance;
                
        if (distanceD < distanceC)
        {
            winningDistance = distanceD;
            foundAngle = SensorD.Angle;
        }
        else
        {
            winningDistance = distanceC;
            foundAngle = SensorC.Angle;
        }

        bool bonked = false;

        if (winningDistance < 0)
            bonked = true;
        
        foundAngle = (byte)(foundAngle == 0xFF ? Mathf.RoundToInt(angle / 64f) % 4 * 90 : foundAngle);

        if (bonked)
        {
            position.y -= ScreenMath.DecimalToSubpixels(winningDistance);
            transform.position += new Vector3(0, winningDistance);

            if (foundAngle <= 66 || foundAngle >= 191)
                velocity.y = 0;
            else
            {
                if (Mathf.Abs(velocity.x) >= -velocity.y)
                    velocity.y = 0;
                else
                {
                    grounded = true;
                    groundSpeed = (int)(velocity.y * Mathf.Sign(ScreenMath.Sin(angle)));
                    angle = foundAngle;
                }
            }
        }

        Debug.DrawLine(transform.position + new Vector3(-radius.x, radius.y) + new Vector3(0.45f, 0.55f), transform.position + new Vector3(-radius.x, 0) + new Vector3(0.45f, 0.45f), Color.blue);
        Debug.DrawLine(transform.position + new Vector3(radius.x, radius.y) + new Vector3(0.45f, 0.55f), transform.position + new Vector3(radius.x, 0) + new Vector3(0.45f, 0.45f), Color.yellow);
        Debug.DrawLine(transform.position + new Vector3(-radius.x, -radius.y) + new Vector3(0.45f, -0.45f), transform.position + new Vector3(-radius.x, 0) + new Vector3(0.45f, -0.45f), Color.green);
        Debug.DrawLine(transform.position + new Vector3(radius.x, -radius.y) + new Vector3(0.45f, -0.45f), transform.position + new Vector3(radius.x, 0) + new Vector3(0.45f, -0.45f), Color.cyan);
    }

    void GroundMovement()
    {
        if (left == right)    // Apply natural friction deceleration, as the player's inputs don't tell us to move in any direction
        {
            int direction = (int)Mathf.Sign(groundSpeed);

            if (groundSpeed != 0)
            {
                groundSpeed -= Physics.Deceleration * direction;

                if (Mathf.Sign(groundSpeed) != direction)
                    groundSpeed = 0;
            }
        }
        else if (right)  // Control the player to brake/move to the right
        {
            if (controlLock != 0) return;

            if (groundSpeed >= 0)
            {
                facingRight = true;
                if (groundSpeed < Physics.TopSpeed)
                    groundSpeed = Mathf.Min(groundSpeed + Physics.Acceleration, Physics.TopSpeed);
            }
            else
            {
                groundSpeed += Physics.Brakes;
                if (groundSpeed >= 0)
                {
                    facingRight = true;
                    groundSpeed = 128;
                }
            }
        }
        else    // Control the player to brake/move to the left
        {
            if (controlLock != 0) return;

            if (groundSpeed <= 0)
            {
                facingRight = false;
                if (groundSpeed > -Physics.TopSpeed)
                    groundSpeed = Mathf.Max(groundSpeed - Physics.Acceleration, -Physics.TopSpeed);
            }
            else
            {
                groundSpeed -= Physics.Brakes;
                if (groundSpeed <= 0)
                {
                    facingRight = false;
                    groundSpeed = -128;
                }
            }
        }
    }

    void RollMovement()
    {
        int direction = (int)Mathf.Sign(groundSpeed);
        groundSpeed -= Physics.RollDecel * direction;

        if (GetKeyDown(RawKey.Left) && direction == 1 || GetKeyDown(RawKey.Right) && direction == -1)
        {
            groundSpeed -= Physics.RollBrakes * direction;

            if (Mathf.Sign(groundSpeed) != direction)
            {
                facingRight = direction == -1;
                groundSpeed = 128 * (int)Mathf.Sign(groundSpeed);
            }
            return;
        }
        
        if (Mathf.Sign(groundSpeed) != direction)
        {
            groundSpeed = 0;
            rolling = false;
        }
    }

    void AirMovement()
    {
        if (left == right)
        {

        }
        else if (right)
        {
            facingRight = true;
            if (velocity.x < Physics.TopSpeed)
                velocity.x = Mathf.Min(velocity.x + Physics.AirAccel, Physics.TopSpeed);
        }
        else
        {
            facingRight = false;
            if (velocity.x > -Physics.TopSpeed)
                velocity.x = Mathf.Max(velocity.x - Physics.AirAccel, -Physics.TopSpeed);
        }
    }

    void DisplayPlayer()
    {
        Debug.DrawLine(transform.position, transform.position + new Vector3(1, 1), Color.black);
        Debug.DrawLine(transform.position + new Vector3(1, 0), transform.position + new Vector3(2, 1), Color.white);
        Debug.DrawLine(transform.position + new Vector3(-1, 0), transform.position + new Vector3(0, 1), Color.white);
        Debug.DrawLine(transform.position + new Vector3(0, 1), transform.position + new Vector3(1, 2), Color.white);
        Debug.DrawLine(transform.position + new Vector3(0, -1), transform.position + new Vector3(1, 0), Color.white);

        if (grounded)
            rotation = angle;

        GFX.FlipX = !facingRight;
        GFX.FlipY = false;
        GFX.Offset = offset;
        GFX.Angle = rotation;
        GFX.Alpha = alpha;
        GFX.Scale = scale;
    }

    void Update()
    {
        UpdateControls();
        radius = !rolling ? standRadius : rollingRadius;
        
        if (grounded)
        {          
            if (rolling)
                RollUpdate();
            else
                GroundUpdate();
        }
        else
        {
            angle = 0;
            balancing = BalanceType.None;
            groundMode[0] = groundMode[1] = CollisionMode.Floor;
            AirUpdate();
        }

        if (CDYSpeedLimit)
            velocity.y = Mathf.Min(velocity.y, 4096);
        
        DisplayPlayer();
    }
    
    void GroundUpdate()
    {
        CheckControlPrevention();
        CheckSpindash();
        AdjustGroundSpeed();

        // Good ol' exiting the loop cause the player jumped, freezing for that frame
        if (CheckJump()) return;

        GroundMovement();
        CheckPlayerState();
        // Fix the fact these will be one frame late on position
        PushSensors();
        CheckRoll();
        MovePlayer();
        GroundSensors();
        CheckAngleSlipping();
    }

    void RollUpdate()
    {
        AdjustGroundSpeed();

        if (CheckJump()) return;
        
        RollMovement();
        PushSensors();
        MovePlayer();
        GroundSensors();
        CheckAngleSlipping();
    }

    void AirUpdate()
    {
        CheckVariableJumpHeight();
        CheckTransformSuper();
        AirMovement();
        AirDrag();
        MovePlayer();
        AddGravity();
        CheckUnderwater();
        RotateToZero();
        AirSensors();
    }
}
