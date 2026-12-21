# Table Tennis Choppers — Stroke, Serve & Spin Reference Notes

These notes document the technique references used while rebuilding the gameplay, paddle animations, spin
visualisation and serve solver. Reference clips (downloaded for study only, not shipped) and extracted contact
sheets are kept on the external SSD under `/Volumes/Seagate/TTH_References/`.

## Video references studied

| Reference clip | What was studied | How it shaped the game |
|---|---|---|
| **Fan Zhendong forehand loop (240 fps)** — `gdU4l98m_hQ` | Split-second contact: bat drops below the ball, then brushes upward over the top while the body rotates; sharp follow-through. | The topspin rig now starts below/behind the ball with a closed face and sweeps **up and over the top** to an above/behind contact pose, then follows through high and across. |
| **The Art of the Pendulum Sidespin (slow motion)** — `jSQxi-b21YA` | High elbow, forearm/wrist "pendulum" sweep from the server's right to left, bat laid under the ball. | Pendulum serve cradles the ball, winds up right of the toss, swings **under and across the ball** from right to left, and follows through across the body. Reverse Pendulum is its mirror. |
| **Table tennis serves in 8× slow motion (240 fps)** — `dolQO-M8LJE` | Toss → wind-up → contact → follow-through timing and how servers hide/release spin at the contact instant. | Serves now use a full held → toss/wind-up → contact → follow-through → recover routine with the ball visibly tossed above the bat. |
| **Ma Long serves in slow motion** — `7sRIAnLf818`, `Gm4WPMLTQJE`, `QuUCmOZqMh0` | Different serve types from the same player; how the toss, paddle height and wrist action differ per serve. | Flick Punch uses a lower toss; Ghost Chop is a straight high-to-low slice; Tomahawk is an axe action from high right; Hook is an upright blade wrapping the side of the ball. |
| **Basic chop technique against underspin** — `snJonrktwak` | Bat raised to shoulder/above-ball height, then chopped firmly down and forward under the ball with an open face. | Forehand and backhand chops now wind up **above and behind** the ball and brush **down underneath** it, producing reverse roll, a floating flight and a checking bounce. |

## Written technique references

- Greg's Table Tennis Pages — *Forehand Pendulum Backspin / Sidespin Serve*: bat contacts slightly underneath and to the side of the ball on the downswing; follow-through finishes across; contact is hidden only by speed, not by missing the ball.
- HJ Ping Pong — *How Spin Works in Table Tennis*: bat moving upward through the top = topspin (dips, kicks forward); bat moving downward through the bottom = backspin (floats, slows, checks); across the side = sidespin (curves and kicks sideways). Contact clock-face mapping (12 / 6 o'clock) matches the over/under contact poses used in the rig.
- Elevate Your Ping / Table Tennis Arena — *Forehand Chop*: slight open face, contact underneath, swing down and forward (not straight down).
- Spinfinity / PingPong King / Racket Insight — *Forehand Topspin Loop*: closed bat, accelerate forward and upward, brush the top of the ball, finish high and balanced.

## Mapping to implementation

| User-visible feature | Implementation |
|---|---|
| No automatic shots in normal play | `MatchController` only swings after tap/click, swipe or key press; TOSS needs a later SERVE tap, and a dropped toss retries. `autoPlay` is a command-line test driver only. |
| Exact bat-to-ball contact | Paddle poses are solved in world space from the ball centre (`PaddleGeo.ContactGap` = visual ball radius + rubber thickness). The contact frame is held for 18 ms so the rendered pose and physics impulse coincide; contact sheets use a debug freeze. |
| Serve choreography | `PaddleAnimLib` holds six serve routines. Held pose cradles the ball, toss pulls to wind-up, strike is a Bezier sweep to the exact contact pose, then follow-through/recover. Rival uses the mirrored local frame. |
| No serves clipping the net | `BallPhysics.SolveServe` is a multi-start damped-Newton solver running the exact live substep physics. It requires ≥ 7 cm centre clearance over the net and validates every solution at 60, 90 and 144 Hz before returning it. |
| Visible spin | Ball texture has asymmetric panels, seams, print arcs and four logos. `MatchController.UpdateBallVisual` rotates it around the true spin axis (stylised speed); trails, directional hit sparks and the HUD spin call-out (direction icon, RPM, expected bounce behaviour) carry the rest. The earlier camera-facing spin-orbit halo/dots and billboard contact rings around the ball were removed in v2.1.1. |
| Chops hit under the ball / loops over it | Contact normals in `PaddleAnimLib`: topspin contact is above/behind the ball with the bat starting below; chop contact is below/behind with the bat starting above. |
| Readable pace | Shot flight times were re-tuned for lower, cleaner arcs and the presentation runs at a slightly slowed match clock (`NormalGameSpeed = 0.86`) so wind-ups, spin and bounces are easy to read. |
