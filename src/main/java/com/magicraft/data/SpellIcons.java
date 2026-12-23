package com.magicraft.data;

import java.util.LinkedHashMap;
import java.util.Map;

/**
 * Maps each Magicraft spell icon to the {@code custom_model_data} value that selects its
 * model, generated together with the models in {@code assets/magicraft/models/item}.
 */
public final class SpellIcons {
    private static final Map<String, Integer> INDEX = new LinkedHashMap<>();

    static {
        INDEX.put("1001", 1);
        INDEX.put("1002", 2);
        INDEX.put("1003", 3);
        INDEX.put("1004", 4);
        INDEX.put("1005", 5);
        INDEX.put("1006", 6);
        INDEX.put("1007", 7);
        INDEX.put("1008", 8);
        INDEX.put("1009", 9);
        INDEX.put("1010", 10);
        INDEX.put("1011", 11);
        INDEX.put("1012", 12);
        INDEX.put("1013", 13);
        INDEX.put("1014", 14);
        INDEX.put("1015", 15);
        INDEX.put("1016", 16);
        INDEX.put("1017", 17);
        INDEX.put("1018", 18);
        INDEX.put("1019", 19);
        INDEX.put("1020", 20);
        INDEX.put("1021", 21);
        INDEX.put("1022", 22);
        INDEX.put("1023", 23);
        INDEX.put("1024", 24);
        INDEX.put("1025", 25);
        INDEX.put("1026", 26);
        INDEX.put("1027", 27);
        INDEX.put("1028", 28);
        INDEX.put("1029", 29);
        INDEX.put("1030", 30);
        INDEX.put("1031", 31);
        INDEX.put("1032", 32);
        INDEX.put("1033", 33);
        INDEX.put("1034", 34);
        INDEX.put("1035", 35);
        INDEX.put("1036", 36);
        INDEX.put("2001", 37);
        INDEX.put("2002", 38);
        INDEX.put("2003", 39);
        INDEX.put("2004", 40);
        INDEX.put("2005", 41);
        INDEX.put("2006", 42);
        INDEX.put("2007", 43);
        INDEX.put("3001", 44);
        INDEX.put("3002", 45);
        INDEX.put("3003", 46);
        INDEX.put("3004", 47);
        INDEX.put("3005", 48);
        INDEX.put("3006", 49);
        INDEX.put("3007", 50);
        INDEX.put("3008", 51);
        INDEX.put("3009", 52);
        INDEX.put("3010", 53);
        INDEX.put("3011", 54);
        INDEX.put("3012", 55);
        INDEX.put("3013", 56);
        INDEX.put("3014", 57);
        INDEX.put("3015", 58);
        INDEX.put("3101", 59);
        INDEX.put("3102", 60);
        INDEX.put("3103", 61);
        INDEX.put("3104", 62);
        INDEX.put("3105", 63);
        INDEX.put("3106", 64);
        INDEX.put("3107", 65);
        INDEX.put("3108", 66);
        INDEX.put("3109", 67);
        INDEX.put("3110", 68);
        INDEX.put("3111", 69);
        INDEX.put("3112", 70);
        INDEX.put("3113", 71);
        INDEX.put("3114", 72);
        INDEX.put("3115", 73);
        INDEX.put("3116", 74);
        INDEX.put("3117", 75);
        INDEX.put("3118", 76);
        INDEX.put("3119", 77);
        INDEX.put("3120", 78);
        INDEX.put("3121", 79);
        INDEX.put("3122", 80);
        INDEX.put("3123", 81);
        INDEX.put("3124", 82);
        INDEX.put("3125", 83);
        INDEX.put("3126", 84);
        INDEX.put("3127", 85);
        INDEX.put("3128", 86);
        INDEX.put("3129", 87);
        INDEX.put("3130", 88);
        INDEX.put("3131", 89);
        INDEX.put("3132", 90);
        INDEX.put("3134", 91);
        INDEX.put("3135", 92);
        INDEX.put("3201", 93);
        INDEX.put("3202", 94);
        INDEX.put("3203", 95);
        INDEX.put("3204", 96);
        INDEX.put("3205", 97);
        INDEX.put("4001", 98);
        INDEX.put("4002", 99);
        INDEX.put("4003", 100);
        INDEX.put("4004", 101);
        INDEX.put("4005", 102);
        INDEX.put("4006", 103);
        INDEX.put("4007", 104);
        INDEX.put("4008", 105);
        INDEX.put("4010", 106);
        INDEX.put("4011", 107);
        INDEX.put("4012", 108);
        INDEX.put("4013", 109);
        INDEX.put("4014", 110);
        INDEX.put("4015", 111);
        INDEX.put("4016", 112);
        INDEX.put("4017", 113);
        INDEX.put("4018", 114);
        INDEX.put("4019", 115);
        INDEX.put("4020", 116);
        INDEX.put("4021", 117);
        INDEX.put("4022", 118);
        INDEX.put("4023", 119);
        INDEX.put("4024", 120);
        INDEX.put("4025", 121);
        INDEX.put("4026", 122);
        INDEX.put("4027", 123);
        INDEX.put("4028", 124);
        INDEX.put("4029", 125);
        INDEX.put("4030", 126);
        INDEX.put("4031", 127);
        INDEX.put("4032", 128);
        INDEX.put("4033", 129);
        INDEX.put("4034", 130);
    }

    private SpellIcons() {}

    /** Model selector for one icon, defaulting to the first icon when unknown. */
    public static int index(String icon) {
        if (icon == null) {
            return 1;
        }
        Integer value = INDEX.get(icon);
        return value == null ? 1 : value;
    }

    public static int count() {
        return INDEX.size();
    }
}
