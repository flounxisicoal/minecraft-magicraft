package com.magicraft.data;

import java.util.LinkedHashMap;
import java.util.Map;

/** Relic table generated from Magicraft's RelicConfig / TextConfig_Relic tables. */
public final class RelicDefs {
    private static final Map<Integer, RelicDef> BY_ID = new LinkedHashMap<>();

    static {
        BY_ID.put(1, new RelicDef(1, "\u6cf0\u5766\u62a4\u80a9", "Titan's Pauldrons", "\u751f\u547d\u4e0a\u9650+int1\\\u4f53\u578b\u00d7int2&Multiplier\\\u540e\u5750\u529bint3%", 2, 20, 115, -40, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(2, new RelicDef(2, "\u6e38\u4fa0\u77ed\u9774", "Ranger's Boots", "\u514d\u75ab\u5730\u9762\u51cf\u901f\u548c\u6bd2\u6db2\uff08\u65bd\u6cd5\u51cf\u901f\u9664\u5916\uff09\\\u79fb\u901f+int1%", 1, 15, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(3, new RelicDef(3, "\u6811\u7cbe\u540a\u5760", "Tree Spirit Pendant", "\u5f53\u751f\u547d\u4f4e\u4e8eint1\u65f6\uff0c\u751f\u547d\u4f1a\u7f13\u6162\u6062\u590d\u5230int1", 3, 30, 1, 0, 0.5000f, 0.0000f, 0.0000f));
        BY_ID.put(4, new RelicDef(4, "\u4e13\u6ce8\u62a4\u7b26", "Talisman of Focus", "\u5f53\u4f60\u7ad9\u5728\u539f\u5730\u4e0d\u52a8\u65f6\uff0c\u6700\u591a\u80fd\u51cf\u5c11int1%\u7684\u65bd\u6cd5\u95f4\u9694\u3001\u51b7\u5374\u3001\u6563\u5c04", 1, 50, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(5, new RelicDef(5, "\u590d\u5236\u624b\u5957", "Replica Gloves", "\u6bcf\u6b21\u53d1\u5c04\u6cd5\u672f\u65f6\uff0c\u6709int1%\u6982\u7387\u671d\u968f\u673a\u65b9\u5411\u590d\u5236\u4e00\u4efd", 2, 25, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(6, new RelicDef(6, "\u6e34\u8840\u9b54\u773c", "Bloodthirsty Gaze", "\u751f\u547d\u672a\u6ee1\u65f6\u51fb\u6740\u654c\u4eba\uff0c\u6709int1%\u7684\u6982\u7387\u6062\u590dint2\u8840", 5, 20, 1, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(7, new RelicDef(7, "\u9b42\u9aa8\u4e4b\u5323", "Soulbone Casket", "\u51fb\u6740\u654c\u4eba\u6709int1%\u6982\u7387\u6216\u6bcf\u95f4\u96945\u79d2\u4ea7\u751f\u4e00\u4e2a\u8ffd\u8e2a\u654c\u4eba\u5e76\u9020\u6210Int2*PowFloat3&DMG\u70b9\u4f24\u5bb3\u7684\u7075\u9b42", 10, 20, 100, 0, 0.0000f, 0.0000f, 1.5000f));
        BY_ID.put(8, new RelicDef(8, "\u9b42\u9aa8\u94e0\u7532", "Soulbone Armor", "\u6bcf\u5f53\u654c\u4eba\u6b7b\u4ea1\uff0c\u6709int1%\u7684\u6982\u7387\u4ea7\u751f\u4e00\u4e2a\u73af\u7ed5\u81ea\u8eab\u7684\u62a4\u76fe", 5, 20, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(9, new RelicDef(9, "\u611f\u7535\u738b\u51a0", "Electrified Crown", "\u53d7\u5230\u4f24\u5bb3\u65f6\uff0c\u5bf9\u6240\u6709\u654c\u4eba\u9020\u6210\u5176\u6700\u5927\u751f\u547dfloat1%(\u9996\u9886float2%)+Int1*PowFloat3&DMG\u70b9\u4f24\u5bb3", 3, 20, 0, 0, 10.0000f, 0.2000f, 1.5000f));
        BY_ID.put(10, new RelicDef(10, "\u9b54\u9aa8\u5c3e", "Demonbone Tail", "\u6bcf\u5f53\u654c\u4eba\u6b7b\u4ea1\uff0c\u90fd\u4f1a\u5728\u8eab\u540e\u8ddf\u968f\u4e00\u4e2a\u9b54\u6cd5\u5f39\uff0c\u4f24\u5bb3\u4e3a\u6b7b\u4ea1\u654c\u4eba\u6700\u5927\u751f\u547d\u503c\u7684int1%", 1, 10, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(11, new RelicDef(11, "\u9a91\u58eb\u4e4b\u9774", "Knight's Boots", "\u514d\u75ab\u6bd2\u6db2\uff0c\u7c98\u6db2\uff0c\u5730\u9762\u5c16\u523a", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(12, new RelicDef(12, "\u5b88\u62a4\u7cbe\u7075", "Guardian Sprite", "\u62e5\u6709int1\u4e2a\u53ef\u4ee5\u5e2e\u4f60\u62e6\u622a\u6cd5\u672f\u7684\u7cbe\u7075", 5, 3, 30, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(13, new RelicDef(13, "\u7cbe\u7075\u7fbd\u7ffc", "Sprite Wings", "\u4f60\u98de\u8d77\u6765\u4e86", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(14, new RelicDef(14, "\u6dd8\u91d1\u8005\u624b\u5957", "Prospector's Gloves", "\u6bcf\u5f53\u51fb\u6740\u654c\u4eba\uff0c\u6709int1%\u7684\u6982\u7387\u6389\u843d\u91d1\u5e01", 3, 8, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(15, new RelicDef(15, "\u6dd8\u91d1\u8005\u8f6f\u7532", "Prospector's Vest", "\u751f\u547d\u672a\u6ee1\u65f6\u62fe\u53d6\u91d1\u5e01\u4f1a\u6062\u590d\u76f8\u7b49\u7684\u751f\u547d", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(16, new RelicDef(16, "\u9b42\u9aa8\u62a4\u80a9", "Soulbone Pauldrons", "\u589e\u52a0int1\u70b9\u62a4\u76fe\\\u6bcf\u51fb\u6740int2\u4e2a\u654c\u4eba\u83b7\u5f97int3\u70b9\u62a4\u76fe", 1, 20, 3, 1, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(17, new RelicDef(17, "\u6811\u7cbe\u80a9\u7532", "Treant Shoulderguards", "\u6bcf\u8fdb\u5165\u4e00\u6247\u95e8\u83b7\u5f97int1\u70b9\u62a4\u76fe", 5, 3, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(18, new RelicDef(18, "\u6dd8\u91d1\u8005\u91d1\u676f", "Prospector's Goblet", "\u8fdb\u95e8\u65f6\u4f1a\u83b7\u5f97\u8eab\u4e0a\u91d1\u5e01\u7684int1%\u7684\u91d1\u5e01\uff0c\u6700\u591aint2", 3, 5, 10, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(19, new RelicDef(19, "\u6811\u7cbe\u957f\u888d", "Treant Robe", "\u751f\u547d\u672a\u6ee1\u65f6\u8fdb\u95e8\u6062\u590dint1\u70b9\u751f\u547d", 5, 5, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(20, new RelicDef(20, "\u6b7b\u795e\u9762\u5177", "Reaper Mask", "\u6709float1%\u7684\u6982\u7387\u76f4\u63a5\u6740\u6b7b\u4e00\u4e2a\u975e\u9996\u9886\u5355\u4f4d", 1, 0, 0, 0, 1.0000f, 0.0000f, 0.0000f));
        BY_ID.put(21, new RelicDef(21, "\u8d64\u8272\u811a\u73af", "Crimson Anklet", "\u79fb\u901f\u00d7int1&Multiplier\\\u672a\u53d7\u4f24\u65f6\uff0c\u79fb\u901f\u500d\u7387\u5728float1\u79d2\u5185\u9010\u6e10\u5347\u81f3\u00d7int2&Multiplier", 1, 70, 140, 0, 8.0000f, 0.0000f, 0.0000f));
        BY_ID.put(22, new RelicDef(22, "\u6885\u6797\u5e3d", "Merlin's Hat", "\u6700\u5927\u9b54\u6cd5\u503c+int1", 5, 30, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(23, new RelicDef(23, "\u6885\u6797\u6cd5\u888d", "Merlin's Robe", "\u9b54\u6cd5\u6062\u590d+int1/\u79d2", 3, 2, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(24, new RelicDef(24, "\u5e78\u8fd0\u8033\u5760", "Fortune Earrings", "\u9057\u7269\u9009\u9879+int1", 2, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(25, new RelicDef(25, "\u6885\u6797\u957f\u987b", "Merlin's Beard", "\u73a9\u5bb6\u81ea\u8eab\u7684\u53ec\u5524\u7269\u4e0a\u9650\u00d7int1\uff0c\u65e0\u6cd5\u4f5c\u7528\u4e8e\u81ea\u884c\u9b54\u5bfc\u4e66\u4e0e\u6756\u7075\u53ec\u5524\u7684\u53ec\u5524\u7269", 1, 2, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(26, new RelicDef(26, "\u7597\u6108\u8170\u5e26", "Healing Belt", "\u6bcf\u6b21\u4f7f\u7528\u836f\u6c34\uff0c\u751f\u547d\u548c\u9b54\u6cd5\u4e0a\u9650\u5404+int1", 5, 2, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(27, new RelicDef(27, "\u65e0\u5c3d\u836f\u74f6", "Endless Elixir", "\u6bcf\u6b21\u4f7f\u7528\u836f\u6c34\u6709int1%\u7684\u6982\u7387\u83b7\u5f97\u4e00\u74f6\u65b0\u836f\u6c34", 1, 30, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(28, new RelicDef(28, "\u5546\u4eba\u5b9d\u73e0", "Merchant's Orb", "\u5f53\u9047\u5230\u5546\u5e97\uff0c\u52a0\u5de5\u623f\uff0c\u6cc9\u6c34\u623f\u65f6\uff0c\u5fc5\u7136\u51fa\u73b0\u7279\u6b8a\u623f\u95f4", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(29, new RelicDef(29, "\u6885\u6797\u957f\u9774", "Merlin's Boots", "\u6bcf\u5f53\u654c\u4eba\u6b7b\u4ea1\u65f6\uff0c\u6062\u590dint1\u70b9MP", 5, 4, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(30, new RelicDef(30, "\u6811\u7cbe\u82b1\u73af", "Treant Circlet", "\u6bcf\u8fdb\u5165\u4e00\u6247\u95e8\u83b7\u5f97int1\u70b9\u4e34\u65f6\u62a4\u76fe", 5, 15, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(31, new RelicDef(31, "\u9b54\u6cd5\u67b7\u9501", "Magic Shackles", "\u6cd5\u6756\u680f\u4f4dint1\\\u6240\u6709\u6cd5\u6756\u683c\u5b50+int2", 1, -1, 1, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(32, new RelicDef(32, "\u70df\u6597", "Smoking Pipe", "\u4e3b\u52a8\u6280\u80fd\u989d\u5916\u5145\u80fd+int1", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(33, new RelicDef(33, "\u6076\u9b54\u4e4b\u5fc3", "Demon Heart", "\u6700\u7ec8\u4f24\u5bb3\u00d7int1&FinalDamageMultiplier", 1, 200, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(34, new RelicDef(34, "\u9a91\u58eb\u80f8\u7532", "Knight's Breastplate", "\u51cf\u5c11RDFfloat3%\u53d7\u5230\u7684\u4f24\u5bb3", 1, 25, 0, 0, 0.0000f, 0.0000f, 4.0000f));
        BY_ID.put(35, new RelicDef(35, "\u51dd\u6ede\u6c34\u6ef4", "Stagnant Droplet", "\u4f7ffloat1&range\u7c73\u5185\u7684\u5927\u90e8\u5206\u654c\u65b9\u98de\u5f39\u51cf\u901f", 1, 0, 0, 0, 3.0000f, 0.0000f, 0.0000f));
        BY_ID.put(36, new RelicDef(36, "\u9b42\u9aa8\u738b\u51a0", "Soulbone Crown", "\u6bcf\u51fb\u6740int1\u4e2a\u654c\u4eba\u83b7\u5f97int2\u70b9\u4e34\u65f6\u62a4\u76fe", 2, 3, 1, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(37, new RelicDef(37, "\u55dc\u5492\u8005\u9762\u5177", "Mask of the Hexer", "\u6bcf\u6709\u4e00\u4e2a\u8bc5\u5492\uff0c\u6240\u6709\u4f24\u5bb3+int1%", 2, 15, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(38, new RelicDef(38, "\u516d\u9762\u9ab0\u5b50", "Six-Sided Die", "\u6bcf\u6b21\u9009\u62e9\u9057\u7269\u5956\u52b1\u65f6\uff0c\u53ef\u5237\u65b0\u9009\u9879int1\u6b21", 5, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(39, new RelicDef(39, "\u7cbe\u7075\u8033", "Elven Ears", "\u65bd\u6cd5\u4e0d\u518d\u51cf\u901f", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(40, new RelicDef(40, "\u5c18\u5c01\u5b9d\u85cf", "Dusty Treasure", "\u968f\u673a\u5347\u7ea7\u4e00\u4e2a\u9057\u7269\uff0c\u5982\u679c\u6ca1\u6709\u53ef\u5347\u7ea7\u9057\u7269\uff0c\u90a3\u4e48\u83b7\u5f97\u4e00\u4e2a\u666e\u901a\u9057\u7269", 10, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(41, new RelicDef(41, "\u9b54\u672f\u957f\u888d", "Magician's Robe", "\u8fdc\u7a0b\u64cd\u63a7\u6cd5\u6756\uff0c\u4f60\u53ef\u4ee5\u6700\u591a\u5728float1\u7c73\u5916\u65bd\u6cd5\u4e86\\\u6cd5\u672f\u5f71\u54cd\u534a\u5f84int1%", 3, -30, 0, 0, 5.0000f, 0.0000f, 0.0000f));
        BY_ID.put(42, new RelicDef(42, "\u56db\u53f6\u8349", "Four-Leaf Clover", "\u6709RDFfloat3%\u7684\u6982\u7387\u95ea\u907f\u6389\u653b\u51fb", 5, 11, 0, 0, 0.0000f, 0.0000f, 9.0000f));
        BY_ID.put(43, new RelicDef(43, "\u6dd8\u91d1\u8005\u9550", "Prospector's Pickaxe", "\u6bcf\u62e5\u6709int1\u4e2a\u91d1\u5e01\uff0c\u6240\u6709\u4f24\u5bb3+int2%", 5, 5, 1, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(44, new RelicDef(44, "\u94bb\u5b54\u5668", "Drill", "\u6240\u6709\u6cd5\u6756\u683c\u5b50+int1", 5, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(45, new RelicDef(45, "\u6f5c\u884c\u8005\u6597\u7bf7", "Rogue Cloak", "\u5f53float1\u79d2\u6ca1\u6709\u653b\u51fb\u5219\u4f1a\u8fdb\u5165\u9690\u8eab\u72b6\u6001\uff0c\u653b\u51fb\u4f1a\u663e\u5f62", 2, 0, 0, 0, 5.0000f, 0.0000f, 0.0000f));
        BY_ID.put(46, new RelicDef(46, "\u65f6\u5149\u6c99\u6f0f", "Hourglass of Time", "\u5f53\u81ea\u8eab\u6b7b\u4ea1\uff0c\u5c06\u83b7\u5f97\u4e00\u6b21\u91cd\u751f\u7684\u673a\u4f1a\u3002\u91cd\u751f\u540e\u6062\u590dint1%\u6700\u5927\u751f\u547d\uff0c\u6b64\u9057\u7269\u6d88\u5931\u3002", 2, 50, 0, 0, 2.0000f, 0.0000f, 0.0000f));
        BY_ID.put(47, new RelicDef(47, "\u706b\u7ed2\u5fc3", "Emberheart", "float1&range\u7c73\u5185\u7684\u654c\u4eba\u6bcf\u79d2\u53d7\u5230Float2*PowFloat3&DMG\u70b9\u4f24\u5bb3", 10, 0, 0, 0, 4.0000f, 16.0000f, 1.5000f));
        BY_ID.put(48, new RelicDef(48, "\u6076\u9b54\u9762\u5177", "Demon Mask", "\u6240\u6709\u4f24\u5bb3\u66b4\u51fb\u7387+int1%", 5, 10, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(49, new RelicDef(49, "\u8d2a\u5a6a\u79cd\u5b50", "Seed of Greed", "\u5438\u6536\u6240\u6709\u751f\u547d\u6062\u590d\uff0c\u5438\u6536\u6ee1int1\u70b9\u540e\u957f\u6210\uff0c\u589e\u52a0int2\u70b9\u6700\u5927\u751f\u547d", 1, 100, 70, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(50, new RelicDef(50, "\u72e9\u730e\u7389\u4f69", "Hunter's Talisman", "\u62e5\u6709\u66f4\u597d\u7684\u89c6\u8ddd", 2, 0, 0, 0, 2.0000f, 1.5000f, 1.5000f));
        BY_ID.put(51, new RelicDef(51, "\u91ce\u517d\u7360\u7259", "Beast Fangs", "\u6240\u6709\u4f24\u5bb3+int1%", 5, 20, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(52, new RelicDef(52, "\u7a7f\u4e91\u7bad", "Cloud Piercer", "\u6cd5\u672f\u53ef\u4ee5\u7a7f\u5899", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(53, new RelicDef(53, "\u6cd5\u6756\u900f\u955c", "Wand Lens", "\u6cd5\u672f\u51fb\u9000+int1%", 3, 50, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(54, new RelicDef(54, "\u9a91\u58eb\u5934\u76d4", "Knight's Helm", "\u73a9\u5bb6\u53d7\u5230\u7684\u65e0\u5dee\u522b\u4f24\u5bb3\u6700\u591a\u4e3afloat1\u70b9", 2, 0, 0, 0, 10.0000f, 0.0000f, 0.0000f));
        BY_ID.put(55, new RelicDef(55, "\u66b4\u6012\u4e4b\u5203", "Blade of Fury", "\u66b4\u51fb\u4f24\u5bb3+int1%", 5, 50, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(56, new RelicDef(56, "\u653e\u5927\u955c", "Magnifying Glass", "\u6cd5\u672f\u548c\u9057\u7269\u7684\u5f71\u54cd\u534a\u5f84+int1%", 5, 20, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(57, new RelicDef(57, "\u91ce\u751f\u89e6\u987b", "Wild Tentacles", "\u79fb\u52a8\u901f\u5ea6+int1%", 5, 25, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(58, new RelicDef(58, "\u5f3a\u4eba\u4f53\u9b44", "Resilient Physique", "\u6240\u6709\u4f24\u5bb3+int1%\\\u53d7\u5230\u7684\u4f24\u5bb3+int2%", 1, 100, 50, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(59, new RelicDef(59, "\u94f6\u4e4b\u94a5", "Silver Key", "\u53ef\u4ee5\u6253\u5f00\u4e00\u5207\u5b9d\u7bb1\u548c\u95e8", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(60, new RelicDef(60, "\u72c2\u66b4\u4e4b\u773c", "Rageful Eye", "\u6bcf\u635f\u5931int1\u70b9\u8840\uff0c\u6240\u6709\u4f24\u5bb3\u589e\u52a0float1%", 5, 3, 0, 0, 1.0000f, 0.0000f, 0.0000f));
        BY_ID.put(61, new RelicDef(61, "\u8fd1\u8ddd\u79bb\u89c2\u5bdf", "Close Observation", "\u663e\u793a\u5355\u4f4d\u8840\u91cf", 2, 0, 0, 0, -3.0000f, 0.0000f, 0.0000f));
        BY_ID.put(62, new RelicDef(62, "\u8840\u4e4b\u94a5", "Blood Key", "\u51fb\u8d25\u9996\u9886\u540e\u5fc5\u5b9a\u51fa\u73b0\u8840\u8272\u9057\u7269\u623f", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(63, new RelicDef(63, "\u6709\u9650\u624b\u5957", "Finite Gloves", "\u6bcf\u9694\u4e00\u6bb5\u65f6\u95f4\u6709\u9650\u624b\u5957\u5f39\u54cd\uff0c\u4f1a\u6740\u6b7b\u573a\u4e0a\u4e00\u534a\u7684\u975e\u9996\u9886\u654c\u4eba", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(64, new RelicDef(64, "\u63a2\u9669\u5bb6\u5e3d", "Explorer's Hat", "\u666e\u901a\u5173\u5361\u4f1a\u591a\u51fa\u4e00\u6247\u95e8", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(65, new RelicDef(65, "\u6ce8\u80fd\u624b\u5370", "Infusion Hand Seal", "\u6240\u6709\u6cd5\u6756\u7684\u540e\u7f6e\u69fd\u5145\u80fd\u6548\u7387+int1%", 5, 20, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(66, new RelicDef(66, "\u9ed1\u8272\u5370\u8bb0", "Black Mark", "\u5546\u5e97\u91cc\u7684\u968f\u673a\u4e00\u4e2a\u5546\u54c1\u514d\u8d39", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(67, new RelicDef(67, "\u767d\u94f6\u7f57\u76d8", "Silver Compass", "\u4e4b\u540e\u7684\u623f\u95f4\u5fc5\u5b9a\u51fa\u73b0\u5b9d\u7bb1\u6216\u96d5\u50cf", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(68, new RelicDef(68, "\u65e0\u5c3d\u5b9d\u7bb1", "Endless Chest", "\u5f00\u542f\u5b9d\u7bb1\u65f6\uff0c\u6709int1%\u7684\u6982\u7387\u518d\u751f\u6210\u4e00\u4e2a\u5b9d\u7bb1", 1, 30, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(69, new RelicDef(69, "\u91cd\u542f\u4e4b\u94a5", "Reboot Key", "\u91cd\u94f8\u8eab\u4e0a\u6240\u6709\u6cd5\u6756\uff0c\u6cd5\u672f\uff0c\u9057\u7269\uff0c\u836f\u6c34\uff0c\u8bc5\u5492\\\u56de\u5230\u6240\u5728\u7ae0\u8282\u7684\u6700\u5f00\u59cb\uff0c\u8be5\u9057\u7269\u76f4\u63a5\u6d88\u5931", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(70, new RelicDef(70, "\u6f58\u591a\u62c9\u7684\u5b9d\u76d2", "Pandora's Box", "\u6bcf\u6b21\u8fdb\u95e8\uff0c\u80cc\u5305\u4e2d\u524dint1\u4e2a\u683c\u5b50\u7684\u6cd5\u672f\u4f1a\u88ab\u91cd\u94f8", 3, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(71, new RelicDef(71, "\u987a\u98ce\u8033", "Keen Ear", "\u53d7\u4f24\u540e\u79fb\u901f\u77ac\u95f4\u63d0\u9ad8int1%\u4e14\u65e0\u654c\uff0c\u6301\u7eedfloat1\u79d2", 1, 160, 0, 0, 0.8000f, 0.0000f, 0.0000f));
        BY_ID.put(72, new RelicDef(72, "\u4e03\u5f69\u62ab\u98ce", "Colorful Cloak", "\u6cd5\u672f\u4f1a\u5f97\u5230\u968f\u673a\u5143\u7d20\u6548\u679c", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(73, new RelicDef(73, "\u8f9f\u90aa\u62a4\u7b26", "Ward Charm", "\u6bcf\u6b21\u8fdb\u95e8\u6709int1%\u7684\u6982\u7387\u968f\u673a\u79fb\u9664\u8eab\u4e0a1\u4e2a\u8bc5\u5492", 1, 33, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(74, new RelicDef(74, "\u9690\u5f62\u7684\u7fc5\u8180", "Invisible Wings", "\u53d7\u5230\u4f24\u5bb3\u65f6\uff0c\u83b7\u5f97\u98de\u884c\u80fd\u529b\uff0c\u79fb\u901f+int1%\u3002\u76f4\u5230\u4e0b\u4e00\u6b21\u8fdb\u95e8", 1, 30, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(75, new RelicDef(75, "\u72c2\u6218\u58eb", "Berserker", "\u8840\u91cf\u4f4e\u4e8eint1%\u65f6\u6240\u6709\u4f24\u5bb3+int2%", 1, 50, 50, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(76, new RelicDef(76, "\u51b7\u5374\u5242", "Coolant", "\u9057\u7269\u4e3b\u52a8\u6280\u80fd\u51b7\u5374\u65f6\u95f4\u7f29\u77edint1%", 3, 25, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(77, new RelicDef(77, "\u6b20\u6761", "IOU", "\u4f7f\u7528\u91d1\u5e01\u6d88\u8d39\u65f6\uff0c\u5982\u679c\u91d1\u5e01\u4e0d\u591f\uff0c\u4f9d\u7136\u53ef\u4ee5\u6d88\u8d39\uff0c\u4f46\u83b7\u5f97\u4e00\u4e2a\u968f\u673a\u8bc5\u5492", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(78, new RelicDef(78, "\u62a4\u5fc3\u955c", "Heartguard Mirror", "\u6062\u590d\u751f\u547d\u65f6\uff0c\u5982\u679c\u751f\u547d\u503c\u5df2\u6ee1\uff0c\u90a3\u4e48\u8f6c\u6362\u4e3a\u62a4\u76fe", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(79, new RelicDef(79, "\u8d22\u7269\u888b", "Valuables Pouch", "\u836f\u6c34\u680f\u4f4dint1\\\u94a5\u5319+int2\\\u91d1\u5e01+int3", 3, -1, 5, 55, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(80, new RelicDef(80, "\u7b2c\u4e8c\u5927\u8111", "Second Brain", "\u989d\u5916\u9009\u62e9int1\u4e2a\u9057\u7269", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(81, new RelicDef(81, "\u5f3a\u5fc3\u5242", "Tonic Booster", "\u751f\u547d\u623f\u6536\u76ca\u63d0\u5347int1%", 3, 30, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(82, new RelicDef(82, "\u62db\u8d22\u94c3\u94db", "Lucky Bell", "\u91d1\u5e01\u623f\u6536\u76ca\u63d0\u5347int1%", 3, 30, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(83, new RelicDef(83, "\u601d\u7ef4\u9501\u5b54", "Mind Keyhole", "\u6bcf\u62e5\u6709int1\u4e2a\u94a5\u5319\uff0c\u6240\u6709\u4f24\u5bb3+int2%", 1, 1, 5, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(84, new RelicDef(84, "\u836f\u6c34\u5e26", "Potion Belt", "\u836f\u6c34\u643a\u5e26\u4e0a\u9650+int1", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(85, new RelicDef(85, "\u5907\u7528\u6756\u5957", "Spare Wand Holster", "\u6cd5\u6756\u643a\u5e26\u4e0a\u9650+int1", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(86, new RelicDef(86, "\u6291\u5236\u7b26\u6587", "Suppression Rune", "\u8eab\u4e0a\u524dint1\u4e2a\u8bc5\u5492\u65e0\u6548", 5, 3, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(901, new RelicDef(901, "\u5e78\u8fd0\u5154\u8033", "Lucky Bunny Ears", "\u6cd5\u672f\u9009\u9879+int1", 3, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(902, new RelicDef(902, "\u516b\u9762\u9ab0\u5b50", "Eight-Sided Die", "\u6bcf\u6b21\u9009\u62e9\u6cd5\u672f\u5956\u52b1\u65f6\uff0c\u53ef\u5237\u65b0\u9009\u9879int1\u6b21", 3, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(903, new RelicDef(903, "\u5b66\u8005\u773c\u955c", "Scholar\u2019s Glasses", "\u989d\u5916\u9009\u62e9int1\u4e2a\u6cd5\u672f", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(931, new RelicDef(931, "\u7075\u4e4b\u955c", "Spirit Mirror", "\u6c38\u4e45\u98de\u884c\\\u6cd5\u6756\u4e0a\u9650+int1\\\u6240\u6709\u6cd5\u6756\u81ea\u52a8\u88c5\u5907\u5b88\u62a4\u6756\u7075+", 3, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(932, new RelicDef(932, "\u5251\u58eb\u62ab\u98ce", "Swordsman Cloak", "\u51b2\u523a\u671f\u95f4\u65e0\u654c\uff0c\u51b2\u523a\u65f6\u4e0d\u6d88\u8017\u9b54\u529b\u503c\u4f7f\u7528\u4e00\u6b21\u6240\u6301\u6cd5\u6756\uff0c\u51b7\u5374\uff1afloat1&CD\u79d2\\\u7834\u9b54\u5251\u7684\u9b54\u8017\u00d7int1&Multiplier", 3, 90, 1, 0, 2.0000f, 0.0000f, 0.0000f));
        BY_ID.put(933, new RelicDef(933, "\u72f4\u72b4", "Bi'an", "\u5524\u56de\u6240\u6709\u72f4\u72b4\u98de\u5251\uff0c\u5bf9\u8fd4\u56de\u8def\u5f84\u4e0a\u7684\u654c\u4eba\u9020\u6210\u4f24\u5bb3\u3002\u51b7\u5374\uff1afloat1&CD\u79d2", 3, 0, 0, 0, 5.0000f, 0.0000f, 0.0000f));
        BY_ID.put(934, new RelicDef(934, "\u6536\u5272\u8005", "Reaper", "\u6cd5\u672f\u65bd\u52a0\u7684\u4e2d\u6bd2\u5c42\u6570\u00d7float1\\\u6bcf\u6b21\u8fdb\u95e8\u65f6\uff0c\u80cc\u5305\u91cc\u5982\u679c\u6709\u53ef\u5408\u6210\u7684\u6cd5\u672f\u4f1a\u88ab\u81ea\u52a8\u5408\u6210", 2, 0, 0, 0, 2.0000f, 0.0000f, 0.0000f));
        BY_ID.put(935, new RelicDef(935, "\u539f\u6837", "Original Form", "\u843d\u5730\u5bf9\u534a\u5f84float1&range\u7c73\u5185\u76ee\u6807\u9020\u6210\u5176\u6700\u5927\u751f\u547dint1%\u7684\u4f24\u5bb3\uff08\u9996\u9886int2%\uff09\uff0c\u51b7\u5374\uff1afloat2&CD\u79d2\\\u5982\u679c\u5927\u5750\u51fb\u6740\u4e86\u4efb\u610f\u654c\u4eba\u5c06\u76f4\u63a5\u51b7\u5374", 2, 50, 10, 0, 2.5000f, 10.0000f, 0.0000f));
        BY_ID.put(936, new RelicDef(936, "\u5fb7\u9c81\u4f0a\u4e4b\u73af", "Druid's Circlet", "float1&range\u7c73\u5185\u7684\u53ec\u5524\u7269\uff0c\u6bcf\u79d2\u53d7\u5230\u73a9\u5bb6int1%\u6700\u5927\u751f\u547d\u503c\u7684\u6cbb\u7597\\float1&range\u7c73\u5185\u7684\u654c\u4eba\uff0c\u6bcf\u79d2\u53d7\u5230\u73a9\u5bb6int2%\u6700\u5927\u751f\u547d\u503c\u7684\u4f24\u5bb3", 3, 10, 10, 0, 4.0000f, 0.0000f, 0.0000f));
        BY_ID.put(937, new RelicDef(937, "\u9e1f\u5634\u9762\u5177", "Beaked Mask", "\u836f\u6c34\u4e0a\u9650+int1\\\u6bcf\u5b8c\u6210int2\u573a\u6218\u6597\uff0c\u5f97\u5230\u4e00\u74f6\u836f\u6c34\\\u559d\u836f\u6c34\u4f1a\u56de\u590dint3\u70b9\u751f\u547d\u503c", 2, 1, 2, 5, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(938, new RelicDef(938, "\u6f5c\u6c34\u670d", "Diving Suit", "\u5f00\u542f\u5b9d\u7bb1\u4f1a\u6389\u843d1\u679a\u968f\u673a\u5f3a\u5316\u9c7c\u53c9\u523a", 2, 1, 2, 5, 2.0000f, 0.0000f, 0.0000f));
        BY_ID.put(939, new RelicDef(939, "\u7b26\u6587\u6cd5\u5e08", "Rune Mage", "\u5728\u5192\u9669\u5f00\u59cb\u65f6\u9009\u62e9\u4e00\u4e2a\u7b26\u6587\u77f3\\\u80fd\u53d1\u73b0\u6240\u6709\u9057\u7269\u6f5c\u5728\u7684\u7b26\u6587\uff0c\u7b26\u6587\u80fd\u63d0\u5347\u7b26\u6587\u6cd5\u5e08\u548c\u7b26\u6587\u77f3\u7684\u80fd\u529b", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(940, new RelicDef(940, "\u9012\u5f52\u5668", "Self-Iteration Device", "\u6309\\KeySprint\u8c03\u6574\u60ac\u6d6e\u7403\u7684\u79fb\u52a8\u65b9\u5f0f", 2, 1, 30, 5, 0.2000f, 0.0000f, 0.0000f));
        BY_ID.put(961, new RelicDef(961, "\u5f3a\u529b\u9c7c\u53c9\u523a", "Enhanced Harpoon Tip", "\u9c7c\u53c9\u4f24\u5bb3+int1%", 999999, 15, 2, 5, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(962, new RelicDef(962, "\u5267\u6bd2\u9c7c\u53c9\u523a", "Poison Harpoon Tip", "\u9c7c\u53c9\u547d\u4e2d\u654c\u4eba\u65f6\u4f1a\u65bd\u52a0int1\u5c42\u4e2d\u6bd2\u6548\u679c", 999999, 2, 2, 5, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(963, new RelicDef(963, "\u95ea\u7535\u9c7c\u53c9\u523a", "Lightning Harpoon Tip", "\u9c7c\u53c9\u547d\u4e2d\u654c\u4eba\u540e\u4f1a\u89e6\u53d1\u8fde\u9501\u95ea\u7535\uff0c\u6bcf\u6b21\u4f24\u5bb3\u4e3a\u4e0a\u4e00\u6b21\u7684\u4f24\u5bb3\u00d7float1&Multiplier\uff08\u9996\u6b21\u6309\u9c7c\u53c9\u4f24\u5bb3\u8ba1\u7b97\uff09\uff0c\u5411float2&range\u7c73\u534a\u5f84\u5185\u7684\u654c\u4eba\u81f3\u591a\u4f20\u90123\u6b21", 999999, 1, 2, 5, 40.0000f, 5.0000f, 0.0000f));
        BY_ID.put(964, new RelicDef(964, "\u5bd2\u51b0\u9c7c\u53c9\u523a", "Ice Harpoon Tip", "\u9c7c\u53c9\u547d\u4e2d\u654c\u4eba\u540e\u4f1a\u4f7f\u76ee\u6807\u51bb\u7ed3float1\u79d2", 999999, 2, 2, 5, 2.0000f, 0.0000f, 0.0000f));
        BY_ID.put(965, new RelicDef(965, "\u706b\u7130\u9c7c\u53c9\u523a", "Flame Harpoon Tip", "\u9c7c\u53c9\u4f24\u5bb3+int1%\uff0c\u9c7c\u53c9\u547d\u4e2d\u654c\u4eba\u540e\u4f1a\u4f7f\u5176\u57282\u79d2\u5185\u6bcf\u79d2\u53d7\u5230\u751f\u547d\u4e0a\u9650float1%\uff08\u9996\u9886float2%\uff09\u7684\u4f24\u5bb3", 999999, 40, 2, 5, 4.0000f, 0.4000f, 0.0000f));
        BY_ID.put(966, new RelicDef(966, "\u6269\u5bb9\u9c7c\u53c9\u523a", "Expanded-Capacity Harpoon Tip", "\u9c7c\u53c9\u5bb9\u91cf\u4e0a\u9650+int1", 999999, 2, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(967, new RelicDef(967, "\u81ea\u52a8\u9c7c\u53c9", "Automatic Harpoon", "\u9c7c\u53c9\u5145\u80fd\u5b8c\u6210\u540e\u81ea\u52a8\u53d1\u5c04\u5e76\u6d88\u9664\u540e\u5750\u529b", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(968, new RelicDef(968, "\u81ea\u52a8\u6536\u5251", "Automatic Sword Recall", "\u98de\u5251\u4f1a\u81ea\u52a8\u56de\u6536", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(999, new RelicDef(999, "\u795e\u5947\u7684\u4e1c\u897f", "Mystical Artifact", "\u6240\u6709\u4f24\u5bb3\u63d0\u5347int1%", 999999, 10, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1000, new RelicDef(1000, "\u8eab\u4f53\u6539\u9020", "Body Modification", "\u6700\u5927\u8840\u91cf\u63d0\u5347int1", 1, 3, 5, 3, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1001, new RelicDef(1001, "\u5b58\u94b1\u7f50", "Piggy Bank", "\u6bcf\u5c42\u6536\u5165+int1%", 9999, 5, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1002, new RelicDef(1002, "\u8865\u7ed9\u4fe1\u53f7\u67aa", "Supply Flare Gun", "\u6bcf\u6b21\u751f\u6210\u8865\u7ed9\u7bb1\u65f6\u989d\u5916\u83b7\u5f971\u4e2a", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1003, new RelicDef(1003, "\u8d35\u5bbe\u5361", "VIP Card", "\u589e\u52a0int1\u4e2a\u6742\u8d27\u5546\u54c1\u4f4d", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1004, new RelicDef(1004, "\u5de8\u65e0\u9738\u80cc\u5305", "Jumbo Backpack", "\u80cc\u5305+int1", 99, 3, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1005, new RelicDef(1005, "\u8fdb\u9636\u5de5\u5320", "Expert Artisan", "\u5408\u6210\u5668\u5c06\u4e00\u76f4\u51fa\u73b0\u5728\u5546\u5e97", 1, 0, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1006, new RelicDef(1006, "\u6377\u5f84\u5956\u7ae0", "Shortcut Medal", "\u6bcf\u5c42\u6700\u7ec8\u6536\u5165xint1&ShortcutMultiplier", 999999, 10, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1007, new RelicDef(1007, "\u73bb\u7483\u5927\u70ae", "Glass Cannon", "\u6700\u7ec8\u4f24\u5bb3\u00d7int2&FinalDamageMultiplier\\\u53d7\u5230\u7684\u4f24\u5bb3\u00d7int1&Multiplier", 9999, 110, 130, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1008, new RelicDef(1008, "\u7f8a\u76ae\u7eb8\u5377\u8f74", "Parchment Scroll", "\u589e\u52a0int1\u4e2a\u8840\u8272\u623f\u95f4\u5546\u54c1\u6570\u91cf", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1009, new RelicDef(1009, "\u9ec4\u91d1\u7532", "Golden Armor", "\u89d2\u8272\u5728\u627f\u53d7\u81f4\u6b7b\u4f24\u5bb3\u65f6\uff0c\u4f1a\u4f7f\u75281\u91d1\u5e01\u62b5\u62631\u4f24\u5bb3\uff0c\u5982\u679c\u91d1\u5e01\u4e0d\u591f\u4e86\u624d\u7b97\u771f\u6b63\u6b7b\u4ea1", 1, 1, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1010, new RelicDef(1010, "\u77ff\u673a", "Mining Rig", "\u6bcf\u5c42\u6536\u5165+int1%", 9999, 80, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(1011, new RelicDef(1011, "\u91cd\u94f8\u5361", "Reforge Card", "\u514d\u8d39\u91cd\u94f8\u5668\u51fa\u73b0\u7684\u9891\u7387\u00d7int1&Multiplier", 4, 200, 0, 0, 0.0000f, 0.0000f, 0.0000f));
        BY_ID.put(10082, new RelicDef(10082, "\u8d22\u5bcc\u94c3\u94db", "Bell of Wealth", "\u6bcf\u5c42\u6536\u5165+int1%", 3, 20, 0, 0, 0.0000f, 0.0000f, 0.0000f));
    }

    private RelicDefs() {}

    public static Map<Integer, RelicDef> all() {
        return BY_ID;
    }

    public static RelicDef get(int id) {
        return BY_ID.get(id);
    }
}
