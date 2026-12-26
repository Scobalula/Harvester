CREATE TABLE installation (path TEXT NOT NULL, hash BLOB NOT NULL);
CREATE TABLE files (
    path TEXT PRIMARY KEY COLLATE NOCASE,
    size INTEGER NOT NULL,
    hash BLOB NOT NULL
);
CREATE TABLE definitions (
    name TEXT NOT NULL COLLATE NOCASE,
    gdf TEXT COLLATE NOCASE,
    fingerprint TEXT NOT NULL
);
CREATE INDEX definition_lookup ON definitions(name, gdf);
