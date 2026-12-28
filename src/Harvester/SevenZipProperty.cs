namespace Harvester;

internal enum SevenZipProperty : byte
{
    End              = 0x00,
    Header           = 0x01,
    MainStreamsInfo  = 0x04,
    FilesInfo        = 0x05,
    PackInfo         = 0x06,
    UnpackInfo       = 0x07,
    SubStreamsInfo   = 0x08,
    Size             = 0x09,
    Checksum         = 0x0A,
    Folder           = 0x0B,
    CodersUnpackSize = 0x0C,
    UnpackStreams    = 0x0D,
    EmptyStream      = 0x0E,
    EmptyFile        = 0x0F,
    Names            = 0x11,
    LastWriteTime    = 0x14
}
