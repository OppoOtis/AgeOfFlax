using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vintagestory.API.Client;
using Vintagestory.API.Client.Tesselation;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace AgeOfFlax.SRC.Common.Blocks
{
    public class BlockCropFlax : BlockCrop
    {
        private ICoreAPI Api;
        private Item brokenFlax;

        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);
            Api = api;
            brokenFlax = Api.World.GetItem(new AssetLocation("ageofflax:flaxbundle-unprocessed"));
        }

        public override ItemStack[] GetDrops(IWorldAccessor world, BlockPos pos, IPlayer byPlayer, float dropQuantityMultiplier = 1f)
        {
            BlockEntityFarmland blockEntityFarmland = world.BlockAccessor.GetBlockEntity(pos.DownCopy()) as BlockEntityFarmland;

            SplitDropStacks = false;
            ItemStack[] array = base.GetDrops(world, pos, byPlayer, 1);
            if (blockEntityFarmland == null)
            {
                List<ItemStack> list = new List<ItemStack>();
                bool hasFlax = false;
                foreach (ItemStack itemStack in array)
                {
                    if (itemStack.Collectible.Code.Path.Contains("flaxbundle-unprocessed"))
                    {
                        hasFlax = true;
                    }
                    list.Add(itemStack);
                }

                if (!hasFlax)
                {
                    if(CurrentCropStage == 9)
                    {
                        ItemStack item = new ItemStack(brokenFlax, GameMath.RoundRandom(world.Rand, 0.8f));
                        if(item.StackSize != 0)
                        {
                            list.Add(item);
                        }
                    }
                    else if(CurrentCropStage == 8)
                    {
                        ItemStack item = new ItemStack(brokenFlax, GameMath.RoundRandom(world.Rand, 0.4f));
                        if (item.StackSize != 0)
                        {
                            list.Add(item);
                        }
                    }
                }

                array = list.ToArray();
            }

            return array;
        }
    }
}
