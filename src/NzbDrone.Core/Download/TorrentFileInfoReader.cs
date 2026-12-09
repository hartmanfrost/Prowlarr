namespace NzbDrone.Core.Download
{
    public interface ITorrentFileInfoReader
    {
        string GetHashFromTorrentFile(byte[] fileContents);
    }

    public class TorrentFileInfoReader : ITorrentFileInfoReader
    {
        public string GetHashFromTorrentFile(byte[] fileContents)
        {
            return TorrentFileLoader.Load(fileContents).V1OrV2.ToHex();
        }
    }
}
