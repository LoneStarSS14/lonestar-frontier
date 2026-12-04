using Content.Client.Silicons.Borgs;
using Content.Shared.Buckle;
using Content.Shared.Humanoid;
using Content.Shared.Rotation;
using Content.Shared.Standing;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;

namespace Content.Client._LoneStar.Standing;

public sealed class LyingDirectionSystem : EntitySystem
{
    [Dependency] private readonly IEyeManager _eyeManager = default!;
    [Dependency] private readonly AnimationPlayerSystem _animation = default!;
    [Dependency] private readonly SharedBuckleSystem _buckle = default!;

    public override void Update(float frameTime)
    {
        var query = EntityQueryEnumerator<StandingStateComponent, RotationVisualsComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var standing, out var rotationVisuals, out var sprite))
        {
            if (standing.Standing
                || _buckle.IsBuckled(uid)
                || _animation.HasRunningAnimation(uid, "rotate")
                || (!HasComp<HumanoidAppearanceComponent>(uid)
                    && (!TryComp<BorgVisualPoseComponent>(uid, out var pose)
                        || (pose.RestState == null && pose.LyingState == null && pose.DeadState == null))))
                continue;

            var transform = Transform(uid);
            var rotation = transform.WorldRotation + _eyeManager.CurrentEye.Rotation;
            var angle = rotation.GetDir() is Direction.SouthEast or Direction.East or Direction.NorthEast or Direction.North
                ? Angle.FromDegrees(270)
                : Angle.FromDegrees(90);

            if (rotationVisuals.HorizontalRotation == angle)
                continue;

            rotationVisuals.HorizontalRotation = angle;
            sprite.Rotation = angle;
        }
    }
}
