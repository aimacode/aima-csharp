namespace aima.core.agent
{
    /**
     * @author Shobhit Lamba
     * @author Ciaran O'Reilly
     * 
     */
    public interface EnvironmentViewNotifier
    {
        /**
	 * A simple notification message, to be forwarded to an Environment's
	 * registered EnvironmentViews.
	 * 
	 * @param msg
	 *            the message to be forwarded to the EnvironmentViews.
	 */
        void notifyViews(String msg);
    }
}
