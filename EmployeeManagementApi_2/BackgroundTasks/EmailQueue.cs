
using System.Threading.Channels;

namespace EmployeeManagementAPI.BackgroundTasks;

public class EmailQueue
{
    private readonly Channel<EmailJob> _queue;

    public EmailQueue()
    {
        var options = new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.Wait
        };

        _queue = Channel.CreateBounded<EmailJob>(options);
    }

    // Add an email job to the queue
    public async ValueTask QueueEmailAsync(EmailJob job)
    {
        await _queue.Writer.WriteAsync(job);
    }

    // Retrieve an email job from the queue
    public async ValueTask<EmailJob> DequeueEmailAsync(
        CancellationToken cancellationToken)
    {
        return await _queue.Reader.ReadAsync(cancellationToken);
    }
}
