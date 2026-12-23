package com.magicraft.wand;

import com.magicraft.item.SpellItem;
import com.magicraft.item.WandItem;
import com.magicraft.registry.MagComponents;
import com.magicraft.registry.MagMenus;
import net.minecraft.server.level.ServerPlayer;
import net.minecraft.world.SimpleContainer;
import net.minecraft.world.entity.player.Inventory;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.inventory.AbstractContainerMenu;
import net.minecraft.world.inventory.Slot;
import net.minecraft.world.item.ItemStack;

import java.util.ArrayList;
import java.util.List;

/**
 * The wand assembly view: one slot holding the wand itself and one slot per spell socket.
 *
 * <p>Magicraft stores spells as an ordered slot list, and enhancers only affect the spell to their
 * right, so the sockets are the actual left-to-right order the caster walks. Wands have between one
 * and seventeen sockets, laid out six per row, and every change is written straight back into the
 * wand's data component.</p>
 */
public class WandMenu extends AbstractContainerMenu {

    /** Sockets the menu always creates; wands with more sockets are widened on demand. */
    public static final int SPELL_SLOTS = WandSlots.MAX;
    private static final int WAND_SLOT = 0;
    private static final int CONTAINER_SIZE = 1 + SPELL_SLOTS;

    /** Top-left of the first socket, and the grid the sockets sit on. */
    private static final int SOCKET_X = 30;
    private static final int SOCKET_Y = 56;
    private static final int SOCKET_STEP = 20;
    /** The wand slot sits above the middle socket pair. */
    private static final int WAND_X = 80;
    private static final int WAND_Y = 30;

    private final SimpleContainer container;
    private final Player player;
    /** Inventory index of the wand stack this menu edits, or -1 when opened without one. */
    private final int wandInventoryIndex;
    private boolean saving;

    /** Client constructor, built from the network opening data. */
    public WandMenu(int containerId, Inventory inventory, int wandInventoryIndex) {
        this(containerId, inventory, createProxy(inventory, wandInventoryIndex), wandInventoryIndex);
    }

    private WandMenu(int containerId, Inventory inventory, SimpleContainer proxy, int wandInventoryIndex) {
        super(MagMenus.WAND.get(), containerId);
        this.container = proxy;
        this.player = inventory.player;
        this.wandInventoryIndex = wandInventoryIndex;
        addSlots(inventory);
        container.addListener(c -> saveToWand());
    }

    private static SimpleContainer createProxy(Inventory inventory, int index) {
        SimpleContainer proxy = new SimpleContainer(CONTAINER_SIZE);
        ItemStack wand = index >= 0 && index < inventory.getContainerSize() ? inventory.getItem(index) : ItemStack.EMPTY;
        proxy.setItem(WAND_SLOT, wand);
        if (wand.getItem() instanceof WandItem) {
            WandData data = wand.get(MagComponents.WAND_DATA.get());
            if (data != null) {
                for (int i = 0; i < SPELL_SLOTS && i < data.slotCount(); i++) {
                    int id = data.spellAt(i);
                    if (id != 0) {
                        proxy.setItem(1 + i, SpellItem.of(com.magicraft.registry.MagItems.SPELL.get(), id));
                    }
                }
            }
        }
        return proxy;
    }

    private void addSlots(Inventory inventory) {
        addSlot(new Slot(container, WAND_SLOT, WAND_X, WAND_Y) {
            @Override
            public boolean mayPlace(ItemStack stack) {
                return stack.getItem() instanceof WandItem;
            }

            @Override
            public int getMaxStackSize() {
                return 1;
            }
        });
        int capacity = wandSlotCount();
        // A short first row is recentred under the wand slot. Slot coordinates are final, so the
        // shift has to be known when the slot is created rather than applied afterwards.
        int rowShift = capacity > 0 && capacity < WandSlots.PER_ROW
                ? ((WandSlots.PER_ROW - capacity) * SOCKET_STEP) / 2 : 0;
        for (int i = 0; i < SPELL_SLOTS; i++) {
            final int index = i;
            addSlot(new Slot(container, 1 + i, socketX(i) + (i < WandSlots.PER_ROW ? rowShift : 0), socketY(i)) {
                @Override
                public boolean mayPlace(ItemStack stack) {
                    // Locked sockets and sockets past the wand's capacity take nothing.
                    return stack.getItem() instanceof SpellItem && index < wandSlotCount() && !wandSlotLocked(index);
                }

                @Override
                public int getMaxStackSize() {
                    return 1;
                }

                @Override
                public boolean isActive() {
                    return index < wandSlotCount();
                }
            });
        }
        for (int row = 0; row < 3; row++) {
            for (int col = 0; col < 9; col++) {
                addSlot(new Slot(inventory, 9 + row * 9 + col, 8 + col * 18, 126 + row * 18));
            }
        }
        for (int col = 0; col < 9; col++) {
            addSlot(new Slot(inventory, col, 8 + col * 18, 192));
        }
    }

    private static int socketX(int index) {
        return SOCKET_X + (index % WandSlots.PER_ROW) * SOCKET_STEP;
    }

    private static int socketY(int index) {
        return SOCKET_Y + (index / WandSlots.PER_ROW) * SOCKET_STEP;
    }

    /** Sockets this wand has for the current player, including relic sockets. */
    private int wandSlotCount() {
        ItemStack wand = container.getItem(WAND_SLOT);
        if (wand.getItem() instanceof WandItem) {
            WandData data = wand.get(MagComponents.WAND_DATA.get());
            return WandSlots.visibleSlots(player, WandItem.wandDef(wand), data);
        }
        return 0;
    }

    private boolean wandSlotLocked(int index) {
        ItemStack wand = container.getItem(WAND_SLOT);
        return wand.getItem() instanceof WandItem && WandItem.wandDef(wand).isSlotLocked(index);
    }

    /** Mirrors the container contents back into the wand component and the player's inventory. */
    private void saveToWand() {
        if (saving || player == null || player.level().isClientSide) {
            return;
        }
        saving = true;
        try {
            ItemStack proxyWand = container.getItem(WAND_SLOT);
            if (wandInventoryIndex >= 0 && proxyWand.getItem() instanceof WandItem) {
                ItemStack real = player.getInventory().getItem(wandInventoryIndex);
                if (!(real.getItem() instanceof WandItem)) {
                    real = proxyWand;
                }
                WandData current = real.get(MagComponents.WAND_DATA.get());
                int capacity = WandSlots.visibleSlots(player, WandItem.wandDef(real), current);
                WandData data = current == null
                        ? WandData.empty(capacity, WandItem.wandDef(real).maxMana()) : current;
                List<Integer> spells = new ArrayList<>(data.spells());
                while (spells.size() < capacity) {
                    spells.add(0);
                }
                for (int i = 0; i < SPELL_SLOTS && i < spells.size(); i++) {
                    ItemStack stack = container.getItem(1 + i);
                    int id = stack.getItem() instanceof SpellItem ? SpellItem.spellId(stack) : 0;
                    spells.set(i, id);
                }
                real.set(MagComponents.WAND_DATA.get(), new WandData(spells, data.mana(), data.cooldown()));
            }
        } finally {
            saving = false;
        }
    }

    @Override
    public void removed(Player player) {
        saveToWand();
        super.removed(player);
    }

    @Override
    public boolean stillValid(Player player) {
        return true;
    }

    @Override
    public ItemStack quickMoveStack(Player player, int index) {
        Slot slot = slots.get(index);
        if (!slot.hasItem()) {
            return ItemStack.EMPTY;
        }
        ItemStack stack = slot.getItem();
        ItemStack copy = stack.copy();

        int activeSpells = 1 + Math.min(SPELL_SLOTS, wandSlotCount());
        if (index < CONTAINER_SIZE) {
            // Container to inventory.
            if (!moveItemStackTo(stack, CONTAINER_SIZE, slots.size(), true)) {
                return ItemStack.EMPTY;
            }
        } else if (!moveItemStackTo(stack, 1, activeSpells, false)) {
            // Inventory to the first free spell socket.
            return ItemStack.EMPTY;
        }
        if (stack.isEmpty()) {
            slot.setByPlayer(ItemStack.EMPTY);
        } else {
            slot.setChanged();
        }
        return copy;
    }

    /** True when the given stack can be put into the wand view. */
    public boolean accepts(ItemStack stack) {
        return stack.getItem() instanceof SpellItem || stack.getItem() instanceof WandItem;
    }

    public static WandMenu fromNetwork(int containerId, Inventory inventory, net.minecraft.network.RegistryFriendlyByteBuf buf) {
        return new WandMenu(containerId, inventory, buf.readVarInt());
    }

    public static void open(ServerPlayer player, int inventoryIndex) {
        player.openMenu(new net.minecraft.world.MenuProvider() {
            @Override
            public net.minecraft.network.chat.Component getDisplayName() {
                return net.minecraft.network.chat.Component.translatable("gui.magicraft.wand");
            }

            @Override
            public AbstractContainerMenu createMenu(int containerId, Inventory inv, Player p) {
                return new WandMenu(containerId, inv, inventoryIndex);
            }
        }, buf -> buf.writeVarInt(inventoryIndex));
    }
}
