# Material Gallery

A native catalog for Fuju's Material 3 Expressive controls. The app bar carries Back, the navigation toggle, the wordmark, search, the theme switch and the window buttons. The full-height navigation rail lists the pages and filters as you type. The home page groups them by category. Settings decides whether the Gallery follows the system's light or dark appearance, whether its colour roles are generated from the system accent (dynamic colour) or stay on the baseline palette, and whether the source of each example starts visible.

Below 720 logical pixels, the menu button opens a scrolling drawer. Below 600, the page takes
the full width and typing in the app bar shows results in place of the page. Use Down to enter
the results, Up to return to the field, Enter to open the focused item and Escape to clear the
query. Widening the window keeps the search text and the current page's draft.

The Foundations page shows the live colour roles, the type scale and the icon set. Each control page pairs a live example with the C# expression that builds it. Use **Code** to show or hide the expression and **Copy** to copy it. Press **Ctrl+F** (**Cmd+F** on macOS) to focus search, **Enter** to open the first match and **Escape** to clear the filter. Titles come first, so typing **search** opens Search bar and **menu** opens Menus. Category names and keywords also find components.

Search for **FAB menu** to expand a floating action button into selectable actions. Search for **floating toolbar** to try standard and emphasized toolbars, horizontal and vertical layouts, and the `WithFab` forms. The scroll example explains how scrolling down collapses action slots and scrolling up reveals them. Compose has no separate docked toolbar form; `WithFab` names the toolbar paired with an independent FAB.

Search for **badge** to compare standalone dots and counts with badges attached to icon buttons; the inbox count updates as you activate it. Search for **divider** to see horizontal, inset and vertical rules. Search for **list** to explore one-, two- and three-line items, supporting text and leading/trailing slots, continuous and segmented groups, selection, a disabled row, and an independently scrollable example.

Search for **navigation bar** to switch between standard and short bars, choose top or start icons and equal-weight or centered destinations, hide the labels of unselected destinations, and try narrow bounded widths and right-to-left layout. Arrow keys move selection, and the selected destination label follows pointer and external selection changes. Search for **navigation rail** to compare the collapsed and expanded forms side by side: both follow one selection, so a choice in either moves the other's indicator over. Search for **navigation drawer** to compare permanent, dismissible and modal drawers. Drag sideways, flick the drawer closed, or dismiss the modal drawer with Escape or the scrim. The modal example owns input while open and returns focus when it closes.

Search for **lazylist** to open **Lists**. Select a row in the 100,000-row list, jump to the middle
or end, then choose **Show selected**. The page keeps the selected key while `UI.List` creates
only the rows in and near the viewport. The counter follows the visible range as you scroll.

Search for **drag handle** to resize the mail panes. Drag horizontally to see the inbox percentage
above the handle. A vertical swipe scrolls the page. Tab to the handle to try the arrow keys, Home and End.

Search for **sliders** to try continuous, discrete, range and vertical sliders. Tap the track to set
the value or drag along it. Swipe up over a horizontal slider to scroll the page. The two vertical
sliders share one value and show it in opposite directions.

Search for **search bar** to filter the gallery's component pages. Use the filter icon for selection controls,
Down and Up to browse matches, and Enter on a result to open its page. Try the contained and docked forms,
then scroll the list under the search app bar. On **App bars**, the pinned search field changes colour with its row.

Search for **autocomplete** to open **Text fields**. Under **Adjustable type**, focus the exercise goal
to see how a custom pair of text styles moves the label above the icon and leaves room for minutes.
In the editable dropdown type `mt` to see the matching
letters underlined. Choose a destination, or press Escape to keep the draft. The read-only Repeat field on
the same page limits the choice to the options in its list. Under **Expressive exposed dropdowns**, choose a
frequency in the standard field and open the vibrant one. Both show the same selection.

On **Tooltips**, compare the desktop tooltip with **Anchored plain tooltip**. Hover over **Reading time**
for a hint, then move away. Click it for a timed hint. In **Rich tooltip**, press Tab to reach the action
and Escape to close the popup.

Search for **time picker** to switch between 12 and 24 hour clock and text input modes. The dialog example edits an isolated draft; Confirm applies it and Cancel discards it.

Search for **date picker** to choose a single date or range, enter dates as text, and try docked and modal pickers. The popup and dialog examples expose commit and cancel behavior.

Search for **scrollbars** to compare a persistent horizontal scrollbar and a fading vertical one.
Use **Start** and **End** to move both views, then switch to **Right to left** to mirror the example.

Search for **pull to refresh** to try both indicators in a local inbox. Pull down at the top of
the list and release, or use **Refresh**. The inbox simulates a response and keeps the latest three
updates. On **Lists**, swipe a message sideways to reveal its action or scroll vertically past it.

Search for **loading indicators** to compare contained and uncontained shape morphing. Adjust determinate progress with the percentage buttons; indeterminate examples rotate and morph continuously. The animations stop when the host enables reduced motion.

Run from the repository root:

```sh
dotnet run --project samples/MaterialGallery/MaterialGallery.csproj
```
