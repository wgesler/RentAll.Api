namespace RentAll.Test;

/// <summary>
/// The transfer pre-save check must give exactly the answers it gave before read-once covered transfers.
/// TransferPrepareSnapshotExpected.Recording was taken from the original code; set RENTALL_WRITE_TRANSFER_SNAPSHOT to a file path to take a new one.
/// </summary>
public class TransferPrepareSnapshotTests
{
    [Fact]
    public async Task CreateTransfer_CheckGivesTheSameAnswersAsBeforeReadOnce()
    {
        var recording = await TransferPrepareTestSupport.RecordAllAsync();

        var writePath = Environment.GetEnvironmentVariable("RENTALL_WRITE_TRANSFER_SNAPSHOT");
        if (!string.IsNullOrWhiteSpace(writePath))
        {
            File.WriteAllText(writePath, recording);
            return;
        }

        var expected = TransferPrepareSnapshotExpected.Recording.Replace("\r\n", "\n").Split('\n');
        var actual = recording.Split('\n');
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
            Assert.Equal(expected[i], actual[i]);
    }
}
