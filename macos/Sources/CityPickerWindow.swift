import AppKit
import Foundation

final class CityPickerWindow: NSPanel, NSTableViewDataSource, NSTableViewDelegate, NSTextFieldDelegate {
    private let searchField = NSTextField()
    private let searchButton = NSButton()
    private let tableView = NSTableView()
    private let selectButton = NSButton()
    private let autoButton = NSButton()
    private let statusLabel = NSTextField(labelWithString: "")

    private var results: [GeoCityResult] = []
    private let onCitySelected: (GeoCityResult?) -> Void

    init(currentCity: String, isManual: Bool, onCitySelected: @escaping (GeoCityResult?) -> Void) {
        self.onCitySelected = onCitySelected
        let rect = NSRect(x: 0, y: 0, width: 380, height: 270)
        super.init(
            contentRect: rect,
            styleMask: [.titled, .closable],
            backing: .buffered,
            defer: false
        )
        self.title = Strings.cityPickerTitle
        self.isFloatingPanel = true
        self.isReleasedWhenClosed = false
        self.level = .floating
        self.center()

        buildUI(currentCity: currentCity, isManual: isManual)
    }

    private func buildUI(currentCity: String, isManual: Bool) {
        guard let content = contentView else { return }

        let mode = isManual ? Strings.cityModeManual : Strings.cityModeAuto
        let cityDisplay = currentCity.isEmpty ? Strings.cityAutoDetect : currentCity
        statusLabel.stringValue = Strings.formatCurrentCity(cityDisplay, mode: mode)
        statusLabel.frame = NSRect(x: 16, y: 234, width: 348, height: 20)
        statusLabel.font = NSFont.boldSystemFont(ofSize: 12)
        content.addSubview(statusLabel)

        searchField.placeholderString = Strings.citySearchPlaceholder
        searchField.frame = NSRect(x: 16, y: 198, width: 256, height: 24)
        searchField.delegate = self
        content.addSubview(searchField)

        searchButton.title = Strings.citySearchButton
        searchButton.bezelStyle = .rounded
        searchButton.frame = NSRect(x: 280, y: 196, width: 84, height: 28)
        searchButton.target = self
        searchButton.action = #selector(searchClicked)
        content.addSubview(searchButton)

        let scroll = NSScrollView(frame: NSRect(x: 16, y: 58, width: 348, height: 126))
        scroll.hasVerticalScroller = true
        scroll.borderType = .bezelBorder

        let col = NSTableColumn(identifier: NSUserInterfaceItemIdentifier("City"))
        col.width = 330
        tableView.addTableColumn(col)
        tableView.headerView = nil
        tableView.dataSource = self
        tableView.delegate = self
        scroll.documentView = tableView
        content.addSubview(scroll)

        selectButton.title = Strings.citySelectButton
        selectButton.bezelStyle = .rounded
        selectButton.frame = NSRect(x: 16, y: 16, width: 132, height: 30)
        selectButton.isEnabled = false
        selectButton.target = self
        selectButton.action = #selector(selectClicked)
        content.addSubview(selectButton)

        autoButton.title = Strings.cityAutoButton
        autoButton.bezelStyle = .rounded
        autoButton.frame = NSRect(x: 158, y: 16, width: 156, height: 30)
        autoButton.target = self
        autoButton.action = #selector(autoClicked)
        content.addSubview(autoButton)
    }

    @objc private func searchClicked() {
        let query = searchField.stringValue.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !query.isEmpty else { return }
        searchButton.isEnabled = false
        selectButton.isEnabled = false
        results = []
        tableView.reloadData()

        WeatherService.searchCity(query: query, useEnglish: Strings.useEnglish) { [weak self] found in
            guard let self = self else { return }
            self.searchButton.isEnabled = true
            self.results = found
            self.tableView.reloadData()
            if !found.isEmpty {
                self.tableView.selectRowIndexes(IndexSet(integer: 0), byExtendingSelection: false)
                self.selectButton.isEnabled = true
            }
        }
    }

    @objc private func selectClicked() {
        let row = tableView.selectedRow
        guard row >= 0 && row < results.count else { return }
        onCitySelected(results[row])
        close()
    }

    @objc private func autoClicked() {
        onCitySelected(nil)
        close()
    }

    func control(_ control: NSControl, textView: NSTextView, doCommandBy commandSelector: Selector) -> Bool {
        if commandSelector == #selector(NSResponder.insertNewline(_:)) {
            searchClicked()
            return true
        }
        return false
    }

    func numberOfRows(in tableView: NSTableView) -> Int {
        results.count
    }

    func tableView(_ tableView: NSTableView, viewFor tableColumn: NSTableColumn?, row: Int) -> NSView? {
        let id = NSUserInterfaceItemIdentifier("CityCell")
        let label: NSTextField
        if let reused = tableView.makeView(withIdentifier: id, owner: self) as? NSTextField {
            label = reused
        } else {
            label = NSTextField(labelWithString: "")
            label.identifier = id
            label.lineBreakMode = .byTruncatingTail
        }
        label.stringValue = results[row].displayName
        return label
    }

    func tableViewSelectionDidChange(_ notification: Notification) {
        selectButton.isEnabled = (tableView.selectedRow >= 0 && tableView.selectedRow < results.count)
    }
}
