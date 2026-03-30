using Microsoft.AspNetCore.Components.Server.Circuits;

namespace GSTM.Utilities
{
    public class CustomCircuitHandler : CircuitHandler
    {
        public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            Console.WriteLine("Client reconnected.");
            return base.OnConnectionUpAsync(circuit, cancellationToken);
        }

        public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            Console.WriteLine("Client disconnected.");
            return base.OnConnectionDownAsync(circuit, cancellationToken);
        }
    }
}