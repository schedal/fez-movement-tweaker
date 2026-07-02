using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using FezEngine.Tools;            // ServiceHelper
using FezEngine.Components;       // IInputManager
using FezGame.Services;           // IPlayerManager, IGameCameraManager
using FezGame.Structure;          // ActionType
using FezGame.Tools;              // MovementHelper
using FezGame.Components.Actions; // WalkRun

namespace MovementTweaker
{
    // A single public GameComponent -> HAT instantiates it via (Game) and runs Update
    // inside the game loop. Everything here uses the game's public APIs / services;
    // no MonoMod patching required.
    //
    // Hotkeys (top-row number keys AND numpad; they are unbound in stock FEZ):
    //   1 = decrease air control     2 = increase air control
    //   3 = decrease acceleration    4 = increase acceleration
    public class MovementTweakerComponent : GameComponent
    {
        // --- Stock values, read straight out of the decompiled game code ---
        // WalkRun.MovementHelper = new MovementHelper(walk 4.7f, run 5.875f, 0.2f)
        private const float BaseWalkAccel = 4.7f;
        private const float BaseRunAccel = 5.875f;
        // Fall.Act adds: Transform(UnitX*x, camRot) * 0.15f * 4.7f * dt * 0.15f
        // (trile size * walk accel * air-control constant). We replicate the scalar part:
        private const float AirTermScale = 0.15f * 4.7f * 0.15f;

        // How much each key press moves the dial.
        private const float AirStep = 0.5f;    // 0.5 = half of stock air control per press
        private const float AccelStep = 0.25f; // 0.25 = quarter of stock acceleration per press

        // 1.0 == stock behaviour for both.
        private float _airMultiplier = 1f;
        private float _accelMultiplier = 1f;

        private KeyboardState _prev;

        public MovementTweakerComponent(Game game)
            : base(game)
        {
            _prev = Keyboard.GetState();
            Console.WriteLine("[MovementTweaker] Loaded. Keys: 1/2 = air control down/up, 3/4 = acceleration down/up.");
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            KeyboardState ks = Keyboard.GetState();
            HandleHotkeys(ks);
            _prev = ks;

            ApplyAirControl(gameTime);
        }

        // True only on the frame the key transitions from up -> down (either top-row or numpad).
        private bool JustPressed(KeyboardState ks, Keys top, Keys num)
        {
            bool down = ks.IsKeyDown(top) || ks.IsKeyDown(num);
            bool wasDown = _prev.IsKeyDown(top) || _prev.IsKeyDown(num);
            return down && !wasDown;
        }

        private void HandleHotkeys(KeyboardState ks)
        {
            bool changed = false;

            if (JustPressed(ks, Keys.D1, Keys.NumPad1)) { _airMultiplier = Math.Max(0f, _airMultiplier - AirStep); changed = true; }
            if (JustPressed(ks, Keys.D2, Keys.NumPad2)) { _airMultiplier = Math.Min(10f, _airMultiplier + AirStep); changed = true; }

            if (JustPressed(ks, Keys.D3, Keys.NumPad3)) { _accelMultiplier = Math.Max(0.1f, _accelMultiplier - AccelStep); ApplyAcceleration(); changed = true; }
            if (JustPressed(ks, Keys.D4, Keys.NumPad4)) { _accelMultiplier = Math.Min(4f, _accelMultiplier + AccelStep); ApplyAcceleration(); changed = true; }

            if (changed)
            {
                Console.WriteLine(string.Format(
                    "[MovementTweaker] air control x{0:0.00} | acceleration x{1:0.00}  (1.00 = stock)",
                    _airMultiplier, _accelMultiplier));
            }
        }

        // Grounded acceleration: MovementHelper exposes public setters, so this sticks
        // as soon as we write it and the game's WalkRun.Act reads it every frame.
        private void ApplyAcceleration()
        {
            MovementHelper mh = WalkRun.MovementHelper;
            if (mh == null) return;
            mh.WalkAcceleration = BaseWalkAccel * _accelMultiplier;
            mh.RunAcceleration = BaseRunAccel * _accelMultiplier;
        }

        // Air control: add the same velocity term Fall.Act uses, scaled by (mult - 1),
        // so total air control == stock * mult. At mult == 1 we do nothing.
        private void ApplyAirControl(GameTime gameTime)
        {
            if (Math.Abs(_airMultiplier - 1f) < 1e-4f) return;

            IPlayerManager player = ServiceHelper.Get<IPlayerManager>();
            IInputManager input = ServiceHelper.Get<IInputManager>();
            IGameCameraManager camera = ServiceHelper.Get<IGameCameraManager>();
            if (player == null || input == null || camera == null) return;

            // Match Fall.Act's guard: airborne, controllable, not in the "Suffering" state.
            if (player.Grounded || !player.CanControl || player.Action == ActionType.Suffering) return;

            float x = input.Movement.X;
            if (Math.Abs(x) < 1e-3f) return;

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Vector3 dir = Vector3.Transform(Vector3.UnitX * x, camera.Rotation);
            player.Velocity += dir * AirTermScale * dt * (_airMultiplier - 1f);
        }
    }
}
