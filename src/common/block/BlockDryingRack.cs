using AgeOfFlax.SRC.Common.BlockEntities;
using System;
using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;


namespace AgeOfFlax.SRC.Common.Blocks
{
    internal class BlockDryingRack : Block
    {
        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            api.Logger.Debug("HELLO!!!");
            if (world.Side == EnumAppSide.Client) return true;

            api.Logger.Debug("tries blockEntityScript");

            var be = world.BlockAccessor.GetBlockEntity(blockSel.Position) as BlockEntityDryingRack;
            if (be == null) return false;

            api.Logger.Debug("has blockEntityScript");

            return be.OnInteract(byPlayer);
        }

        public MeshData GenMesh(ICoreClientAPI capi, string shapePath, ITexPositionSource texture)
        {
            Shape shape;
            var tesselator = capi.Tesselator;
            shape = capi.Assets.TryGet(shapePath + ".json").ToObject<Shape>();

            tesselator.TesselateShape(shapePath, shape, out var mesh, texture, new Vec3f(0, 0, 0));
            var rotate = this.Shape.rotateY;
            mesh.Rotate(new Vec3f(0.5f, 0, 0.5f), 0, rotate * GameMath.DEG2RAD, 0);
            return mesh;
        }
    }
}
