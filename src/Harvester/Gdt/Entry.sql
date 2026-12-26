SELECT e.PK_id, e.name, g.name, d.name, e.iGdtSeqNum, e._gdt_linenum, e.FK_parent_id
FROM _entity AS e
JOIN _gdf AS g ON g.PK_id = e.FK_gdf
JOIN _gdt AS d ON d.PK_id = e.FK_gdt
