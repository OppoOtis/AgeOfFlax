using AgeOfFlax.SRC.Common.Blocks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace AgeOfFlax.SRC.Common.BlockEntities
{
    public class BlockEntityDryingRack : BlockEntityDisplayCase
    {
        public override InventoryBase Inventory => inventory;
        public override string InventoryClassName => "dryingrack";
        private InventoryGeneric inventory;

        public ItemSlot flaxSlot => inventory[0];

        static SimpleParticleProperties waterParticleStart;
        static SimpleParticleProperties waterParticleFinish;

        private AssetLocation interactSound;
        
        static Vec2d[] particlePositions = new Vec2d[8]
        {
            new Vec2d(0.2f,0.9375f),
            new Vec2d(0.2f,0.0625f),
            new Vec2d(0.4f,0.9375f),
            new Vec2d(0.4f,0.0625f),
            new Vec2d(0.6f,0.9375f),
            new Vec2d(0.6f,0.0625f),
            new Vec2d(0.8f,0.9375f),
            new Vec2d(0.8f,0.0625f),
        };
        static Vec2d particleOffset = new Vec2d(0.0625f, 0.0625f);

        static Vec3f flaxRotationPivot = new Vec3f(0.5f, 0.03125f, 0.5f);


        public override void Initialize(ICoreAPI api)
        {
            if (inventory == null)
            {
                inventory = new InventoryGeneric(1, InventoryClassName + "-" + Pos, api);
            }

            base.Initialize(api);

            inventory.LateInitialize(InventoryClassName + "-" + Pos, api);


            Dictionary<EnumTransitionType, float> transitionableSpeedMulByType = new Dictionary<EnumTransitionType, float>
            {
                { EnumTransitionType.Dry, 3f }
            };
            inventory.TransitionableSpeedMulByType = transitionableSpeedMulByType;
            container.Reset();

            //particles
            waterParticleStart = new SimpleParticleProperties(1, 1, ColorUtil.ToRgba(175, 113, 184, 232), new Vec3d(), new Vec3d(), new Vec3f(), new Vec3f(), 0.6f, 0.01f, 0.01f, 0.1f, EnumParticleModel.Cube);
            waterParticleStart.WithTerrainCollision = false;
            waterParticleStart.WindAffected = true;
            waterParticleStart.AddPos.Set(0.125f, 0.0625f, 0.125f);
            waterParticleStart.SizeEvolve = new EvolvingNatFloat(EnumTransformFunction.LINEAR, 0.1f);

            waterParticleFinish = new SimpleParticleProperties(1, 1, ColorUtil.ToRgba(125, 113, 184, 232), new Vec3d(), new Vec3d(), new Vec3f(), new Vec3f(), 2f, 1f, 0.2f, 0.2f, EnumParticleModel.Cube);
            waterParticleFinish.WithTerrainCollision = false;
            waterParticleFinish.ShouldDieInLiquid = true;
            waterParticleFinish.WindAffected = true;

            waterParticleStart.DeathParticles = new IParticlePropertiesProvider[] { waterParticleFinish };

            //sound
            interactSound = new AssetLocation("game", "sounds/block/leafy-picking");

            RegisterGameTickListener(OnGameTick, 100);
        }

        public bool OnInteract(IPlayer player)
        {
            var heldSlot = player.InventoryManager.ActiveHotbarSlot;
            var heldItem = heldSlot?.Itemstack;
            var slot = flaxSlot;

            if (heldItem == null && !slot.Empty && player.InventoryManager.TryGiveItemstack(slot.Itemstack.Clone()))
            {
                slot.Itemstack = null;
                slot.MarkDirty();
                MarkDirty();
                Api.World.PlaySoundAt(interactSound, player, null, false, 1f, 1f);
                return true;
            }

            if (heldItem?.Collectible.Code.Path != "flaxbundle-retted") return false;

            if (slot.Empty)
            {
                slot.Itemstack = heldItem.Clone();
                heldSlot.TakeOutWhole();
                heldSlot.MarkDirty();
                slot.MarkDirty();
                MarkDirty();
                Api.World.PlaySoundAt(interactSound, player, null, false, 1f, 1f);
                return true;
            }

            if (slot.Itemstack.Collectible.Code.Path == "flaxbundle-retted")
            {
                int transferable = Math.Min(heldItem.StackSize, slot.Itemstack.Collectible.MaxStackSize - slot.Itemstack.StackSize);
                if (transferable <= 0) return true;

                slot.Itemstack.StackSize += transferable;
                heldSlot.TakeOut(transferable);
                heldSlot.MarkDirty();
                slot.MarkDirty();
                MarkDirty();
                Api.World.PlaySoundAt(interactSound, player, null, false, 1f, 1f);
                return true;
            }

            return false;
        }
        
        private void OnGameTick(float dt)
        {
            if (flaxSlot.Empty || flaxSlot.Itemstack.Collectible.Code.Path != "flaxbundle-retted") 
                return;
            
            int dropletChance = (int)(64f / flaxSlot.Itemstack.StackSize)+1;
            if(Api.World.Rand.Next(0,dropletChance) == 1)
            {
                int amount = (int)Math.Ceiling(flaxSlot.Itemstack.StackSize / 8f);
                SpawnParticle(Api.World.Rand.Next(0, amount));
            }
        }
        
        private void SpawnParticle(int value)
        {
            Vec3d pos = new Vec3d(Pos.X, Pos.Y, Pos.Z) + RotatePositionsY(new Vec3d(particlePositions[value].X, 0.4f, particlePositions[value].Y), Block.Shape.rotateY);
            waterParticleStart.MinPos.Set(pos.X - particleOffset.X, pos.Y, pos.Z - particleOffset.Y);
            Api.World.SpawnParticles(waterParticleStart);
        }

        public static Vec3d RotatePositionsY(Vec3d position, float angleDeg)
        {
            if(angleDeg == 0) return position;

            float radians = GameMath.DEG2RAD * angleDeg;
            float cos = (float)Math.Cos(radians);
            float sin = (float)Math.Sin(radians);

            float x = (float)position.X - 0.5f;
            float z = (float)position.Z - 0.5f;

            float xRot = x * cos + z * sin;
            float zRot = -x * sin + z * cos;

            return new Vec3d(xRot + 0.5f, position.Y, zRot + 0.5f);
        }
        
        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
        {
            if (inventory == null)
            {
                inventory = new InventoryGeneric(1, InventoryClassName + "-" + Pos, Api);

                Dictionary<EnumTransitionType, float> transitionableSpeedMulByType = new Dictionary<EnumTransitionType, float>
                {
                    { EnumTransitionType.Dry, 3f }
                };
                inventory.TransitionableSpeedMulByType = transitionableSpeedMulByType;
                container.Reset();
            }



            ITreeAttribute invTree = tree.GetTreeAttribute("inventory");
            if (invTree != null)
            {
                inventory.FromTreeAttributes(invTree);
            }
            base.FromTreeAttributes(tree, worldForResolving);
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);

            TreeAttribute invTree = new TreeAttribute();
            inventory.ToTreeAttributes(invTree);
            tree["inventory"] = invTree;
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            if (!flaxSlot.Empty && flaxSlot?.Itemstack?.Collectible.Code.Path == "flaxbundle-retted")
            {
                var transitionable = flaxSlot.Itemstack.Collectible.UpdateAndGetTransitionState(Api.World, flaxSlot, EnumTransitionType.Dry);
                int progress = (int)((transitionable.TransitionedHours / transitionable.TransitionHours) * 100);
                dsc.AppendLine($"{progress}% dried");
                dsc.AppendLine();
            }
            
        }

        private MeshData GenItemMesh(ItemStack stack, int count)
        {
            this.nowTesselatingObj = stack.Item;
            MeshData mesh = null;

            if (stack?.Item?.Shape != null)
            {
                try
                {
                    this.capi.Tesselator.TesselateItem(stack.Item, out mesh, this);
                }
                catch { return mesh; }
                if (mesh != null)
                {
                    mesh.RenderPassesAndExtraBits.Fill((short)EnumChunkRenderPass.BlendNoCull);
                }
                if (count == 0)
                {
                    mesh.Rotate(flaxRotationPivot, -110 * GameMath.DEG2RAD, 0, 90 * GameMath.DEG2RAD);
                    mesh.Translate(-0.3f, 0.75f, 0.35f);
                }
                else if (count == 1)
                {
                    mesh.Rotate(flaxRotationPivot, -70 * GameMath.DEG2RAD, 0, 180 * GameMath.DEG2RAD);
                    mesh.Translate(-0.3f, 0.75f, -0.35f);
                }
                else if (count == 2)
                {
                    mesh.Rotate(flaxRotationPivot, -110 * GameMath.DEG2RAD, 0, 0);
                    mesh.Translate(-0.1f, 0.75f, 0.35f);
                }
                else if (count == 3)
                {
                    mesh.Rotate(flaxRotationPivot, -70 * GameMath.DEG2RAD, 0, 270 * GameMath.DEG2RAD);
                    mesh.Translate(-0.1f, 0.75f, -0.35f);
                }
                else if (count == 4)
                {
                    mesh.Rotate(flaxRotationPivot, -110 * GameMath.DEG2RAD, 0, 180 * GameMath.DEG2RAD);
                    mesh.Translate(0.1f, 0.75f, 0.35f);
                }
                else if (count == 5)
                {
                    mesh.Rotate(flaxRotationPivot, -70 * GameMath.DEG2RAD, 0, 0);
                    mesh.Translate(0.1f, 0.75f, -0.35f);
                }
                else if (count == 6)
                {
                    mesh.Rotate(flaxRotationPivot, -110 * GameMath.DEG2RAD, 0, 270 * GameMath.DEG2RAD);
                    mesh.Translate(0.3f, 0.75f, 0.35f);
                }
                else if (count == 7)
                {
                    mesh.Rotate(flaxRotationPivot, -70 * GameMath.DEG2RAD, 0, 90 * GameMath.DEG2RAD);
                    mesh.Translate(0.3f, 0.75f, -0.35f);
                }
                mesh.Scale(new Vec3f(0.5f, 0, 0.5f), 0.95f, 0.95f, 0.95f);
                var rotate = this.Block.Shape.rotateY;
                mesh.Rotate(new Vec3f(0.5f, 0, 0.5f), 0, rotate * GameMath.DEG2RAD, 0); //orient based on direction
            }
            return mesh;
        }

        public override bool OnTesselation(ITerrainMeshPool mesher, ITesselatorAPI tesselator)
        {
            MeshData mesh;
            var shapeBase = "ageofflax:shapes/block/tool/dryingrack/dryingrack";
            if (Api.World.BlockAccessor.GetBlock(Pos, BlockLayersAccess.Default) is BlockDryingRack block)
            {
                var texture = tesselator.GetTextureSource(block);
                mesh = block.GenMesh(Api as ICoreClientAPI, shapeBase, texture);
                mesher.AddMeshData(mesh);


                if (!flaxSlot.Empty)
                {
                    int amount = (int)Math.Ceiling(flaxSlot.Itemstack.StackSize / 8f);

                    for (int i = 0; i < amount; i++)
                    {
                        var tmpStack = flaxSlot.Itemstack;
                        var tmpPath = tmpStack.Collectible.Code.Path;
                        mesh = this.GenItemMesh(tmpStack, i);
                        if (mesh != null)
                        { mesher.AddMeshData(mesh); }
                    }
                }
            }
            return true;
        }
    }
}
