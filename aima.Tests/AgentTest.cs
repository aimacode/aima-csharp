using aima.core.agent;
using aima.core.agent.impl;
using aima.core.util;
using Xunit;

namespace aima.test
{
    /**
     * @author Donato Meoli
     */
    public class AgentTest
    {
        [Fact]
        public void NoOpIsANoOpAlsoAsAnAction()
        {
            Action a = NoOpAction.NO_OP;
            Assert.True(a.isNoOp());
        }

        [Fact]
        public void FrequencyCounterCountsUnseenAndRepeatedKeys()
        {
            var c = new FrequencyCounter<string>();
            Assert.Equal(0, c.getCount("x"));
            c.incrementFor("x");
            c.incrementFor("x");
            c.incrementFor("y");
            Assert.Equal(2, c.getCount("x"));
            Assert.Equal(2.0 / 3.0, c.probabilityOf("x"), 9);
        }
    }
}
