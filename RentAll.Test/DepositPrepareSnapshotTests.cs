namespace RentAll.Test;

/// <summary>
/// The deposit pre-save check must give exactly the answers it gave before read-once was added.
/// DepositPrepareSnapshotExpected.Recording was taken from the original code; set RENTALL_WRITE_PREPARE_SNAPSHOT to a file path to take a new one.
/// </summary>
public class DepositPrepareSnapshotTests
{
    [Fact]
    public async Task PrepareDepositForSave_GivesTheSameAnswersAsBeforeReadOnce()
    {
        var recording = await DepositPrepareTestSupport.RecordAllAsync();

        var writePath = Environment.GetEnvironmentVariable("RENTALL_WRITE_PREPARE_SNAPSHOT");
        if (!string.IsNullOrWhiteSpace(writePath))
        {
            File.WriteAllText(writePath, recording);
            return;
        }

        var expected = DepositPrepareSnapshotExpected.Recording.Replace("\r\n", "\n").Split('\n');
        var actual = recording.Split('\n');
        Assert.Equal(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
            Assert.Equal(expected[i], actual[i]);
    }
}
