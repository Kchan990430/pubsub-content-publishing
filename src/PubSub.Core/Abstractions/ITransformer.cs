namespace PubSub.Core.Abstractions;

/// <summary>Transforms an input message into an output message (a pure function).</summary>
public interface ITransformer<in TIn, out TOut>
{
    TOut Transform(TIn input);
}
