// SPDX-License-Identifier: MIT
pragma solidity ^0.8.20;

import "@openzeppelin/contracts/token/ERC20/ERC20.sol";
import "../ICampaign.sol";

/// @title ReentrantUSDT
/// @notice Malicious 6-decimal ERC20 used ONLY in tests to attempt a reentrancy
///         attack against {Campaign.withdraw}. Re-enters the target on transfer.
contract ReentrantUSDT is ERC20 {
    address public target;
    bool public attack;

    constructor() ERC20("ReentrantUSDT", "rUSDT") {}

    function decimals() public pure override returns (uint8) {
        return 6;
    }

    function mint(address to, uint256 amount) external {
        _mint(to, amount);
    }

    function setTarget(address _target) external {
        target = _target;
    }

    function setAttack(bool _attack) external {
        attack = _attack;
    }

    /// @dev Re-enters the campaign on the next token movement when armed.
    function _update(address from, address to, uint256 value) internal override {
        super._update(from, to, value);
        if (attack && target != address(0)) {
            attack = false; // single shot; the reentrant call is expected to revert
            ICampaign(target).withdraw();
        }
    }
}
